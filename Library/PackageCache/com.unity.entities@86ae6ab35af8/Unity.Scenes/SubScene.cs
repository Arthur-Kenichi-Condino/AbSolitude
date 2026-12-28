using System;
using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using Hash128 = Unity.Entities.Hash128;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
#pragma warning disable 649


namespace Unity.Scenes
{
    #if UNITY_EDITOR
    [InitializeOnLoad]
    internal static class SubSceneUtility
    {
        static SceneSavedAtNewPath s_SceneSavedAtNewPath;

        static bool s_IsCloseUnreferencedSubScenesQueued;

        const string k_KeptOpenSessionStateKeyPrefix = "Unity.Scenes.SubSceneUtility.KeptOpen:";

        static bool IsKeptOpen(Scene scene)
        {
            return SessionState.GetBool(k_KeptOpenSessionStateKeyPrefix + scene.path, false);
        }

        static void KeepOpen(Scene scene)
        {
            SessionState.SetBool(k_KeptOpenSessionStateKeyPrefix + scene.path, true);
        }

        static SubSceneUtility()
        {
            EditorApplication.update += SanitiseOpenedSubScenes;
            EditorApplication.hierarchyChanged += QueueCloseUnreferencedSubScenes;
            EditorSceneManager.sceneClosed += OnSceneClosed;
            EditorSceneManager.sceneSaving += OnSceneSaving;
            EditorSceneManager.sceneSaved += OnSceneSaved;
            AssemblyReloadEvents.beforeAssemblyReload += SubScene.OnBeforeAssemblyReload;
        }

        // This fixes an issue with Unity automatically loading whatever scene you had opened when you last closed it.
        // If you have a SubScene opened for edit and close Unity then remove this SubScene from the Scene (source control revert, manually edit scene file)
        // Then when you next open Unity, it will automatically load the GameObject scene additively, even without a SubScene referencing it
        // TODO: Currently this shows the dangling Scene before removing it (some frame(s) of delay here), needs a better solution
        // TODO: DOTS-3474
        static void SanitiseOpenedSubScenes()
        {
            EditorApplication.update -= SanitiseOpenedSubScenes;
            CloseUnreferencedSubScenes();
        }

        static void OnSceneClosed(Scene scene)
        {
            SessionState.EraseBool(k_KeptOpenSessionStateKeyPrefix + scene.path);
            QueueCloseUnreferencedSubScenes();
        }

        static void QueueCloseUnreferencedSubScenes()
        {
            if (!s_IsCloseUnreferencedSubScenesQueued)
            {
                s_IsCloseUnreferencedSubScenesQueued = true;
                EditorApplication.delayCall += CloseUnreferencedSubScenes;
            }
        }

        internal static void CloseUnreferencedSubScenes()
        {
            s_IsCloseUnreferencedSubScenesQueued = false;

            if (AssetDatabaseCompatibility.IsAssetImportWorkerProcess() || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            SubScene[] subScenes = UnityEngine.Object.FindObjectsByType<SubScene>(FindObjectsInactive.Include);
            for (int i = EditorSceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = EditorSceneManager.GetSceneAt(i);
                if (!scene.isSubScene || !scene.isLoaded || IsKeptOpen(scene))
                    continue;

                // The scene's asset has been deleted. Asking to save would write it back as a new asset, so leave
                // the scene open for the user to handle.
                if (!AssetDatabase.AssetPathExists(scene.path))
                    continue;

                if (IsReferencedBySubScene(scene, subScenes))
                    continue;

                if (scene.isDirty && (Application.isBatchMode || !EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[] { scene })))
                {
                    KeepOpen(scene);
                    continue;
                }

                // Closing the last loaded scene fails, so open an empty scene first.
                if (SceneManager.loadedSceneCount == 1)
                    EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Additive);

                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static bool IsReferencedBySubScene(Scene scene, SubScene[] subScenes)
        {
            foreach (var subScene in subScenes)
            {
                if (subScene == null || subScene.gameObject.scene == scene)
                    continue;

                if (subScene.IsInMainStage() && subScene.EditableScenePath == scene.path)
                    return true;
            }
            return false;
        }

        class SceneSavedAtNewPath
        {
            public string NewPath;
            public List<SubScene> SubScenes = new List<SubScene>();
        }

        static void OnSceneSaving(Scene scene, string path)
        {
            if (SubScene.AllSubScenes.Count == 0)
                return;

            if (scene.path == path)
                return;

            s_SceneSavedAtNewPath = new SceneSavedAtNewPath();
            s_SceneSavedAtNewPath.NewPath = path;
            foreach (var subScene in SubScene.AllSubScenes)
            {
                if (subScene.EditingScene == scene)
                {
                    if (scene.path != path)
                        s_SceneSavedAtNewPath.SubScenes.Add(subScene);
                }
            }

            if (s_SceneSavedAtNewPath.SubScenes.Count == 0)
                s_SceneSavedAtNewPath = null;
        }

        static void OnSceneSaved(Scene scene)
        {
            if (s_SceneSavedAtNewPath == null)
                return;

            var newSceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(s_SceneSavedAtNewPath.NewPath);
            if (newSceneAsset != null && scene.path == s_SceneSavedAtNewPath.NewPath)
            {
                foreach (var subscene in s_SceneSavedAtNewPath.SubScenes)
                {
                    subscene.SceneAsset = newSceneAsset;
                    EditorUtility.SetDirty(subscene);
                }
            }

            s_SceneSavedAtNewPath = null;
        }
    }
#endif

    /// <summary>
    /// Attached to a scene or section entity to reference the <see cref="SubScene"/> that manages it.
    /// </summary>
    public struct SubSceneReference : IComponentData
    {
        /// <summary>
        /// The <see cref="SubScene"/> managing the entity this component is attached to.
        /// </summary>
        public UnityObjectRef<SubScene> SubScene;
    }

    /// <summary>
    /// A component representing a subscene reference.
    /// </summary>
    /// <remarks>Subscenes are SceneAssets which are loaded on demand by the SubScene component.</remarks>
    // TODO: worth adding more information here
    [EntitiesHelpURL("conversion-subscenes")]
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class SubScene : MonoBehaviour
    {
#if UNITY_EDITOR
        [FormerlySerializedAs("sceneAsset")]
        [SerializeField] SceneAsset _SceneAsset;

        static List<SubScene> s_AllSubScenes = new List<SubScene>();

        static bool s_IsReloadingAssemblies;

        /// <summary>
        /// The list of loaded sub scenes.
        /// </summary>
        public static IReadOnlyCollection<SubScene> AllSubScenes { get { return s_AllSubScenes; } }
#endif

        /// <summary>Set when the scene should load.</summary>
        /// <remarks>
        /// Set to true to load the scene automatically when entering Play mode.
        /// Set to false to explicitly load the scene.
        /// </remarks>
        public bool AutoLoadScene = true;

        [SerializeField]
        [HideInInspector]
        Hash128 _SceneGUID;

        [NonSerialized]
        Hash128 _AddedSceneGUID;

#if UNITY_EDITOR

        [NonSerialized]
        bool _IsAddedToListOfAllSubScenes;

        [NonSerialized]
        SceneAsset _SceneAssetInListOfAllSubScenes;

        /// <summary>
        /// Represents the scene asset.
        /// </summary>
        public SceneAsset SceneAsset
        {
            get { return _SceneAsset; }
            set
            {
                if (_SceneAsset == value)
                    return;

                // If the SceneAsset has been loaded we need to close it before changing to a new SceneAsset reference so we
                // don't end up with loaded scenes which are not visible in the Hierarchy.
                if (_SceneAsset != null)
                {
                    Scene scene = EditingScene;
                    if (scene.isLoaded && scene.isSubScene && !IsSceneAssetReferencedByOtherSubScene(_SceneAsset))
                        EditorSceneManager.CloseScene(scene, true);
                }

                _SceneAsset = value;
                OnValidate();
            }
        }

        /// <summary>
        /// Represents the scene name.
        /// </summary>
        public string SceneName
        {
            get { return _SceneAsset != null ? _SceneAsset.name : ""; }
        }

        /// <summary>
        /// Represents the color of the Hierarchy panel.
        /// </summary>
        [Obsolete("HierarchyColor is no longer supported in the Hierarchy window.", true)]
        public Color HierarchyColor { get; set; } = Color.gray;

        /// <summary>
        /// Represents the path of the SceneAsset.
        /// </summary>
        public string EditableScenePath
        {
            get
            {
                return _SceneAsset != null ? AssetDatabase.GetAssetPath(_SceneAsset) : "";
            }
        }

        /// <summary>
        /// Represents the editing scene.
        /// </summary>
        public Scene EditingScene
        {
            get
            {
                if (_SceneAsset == null)
                    return default(Scene);

                return EditorSceneManager.GetSceneByPath(AssetDatabase.GetAssetPath(_SceneAsset));
            }
        }

        /// <summary>
        /// Returns whether the subscene is open for editing.
        /// </summary>
        public bool IsLoaded
        {
            get { return EditingScene.isLoaded; }
        }

        /// <summary>
        /// Returns true if another active SubScene already references the same SceneAsset.
        /// </summary>
        /// <param name="logWarning">Log a warning to the console. Use false when calling from frequently-invoked code like inspector drawing.</param>
        internal bool IsDuplicateSubScene(bool logWarning = false)
        {
            if (!IsInMainStage())
                return false;

            if (SceneAsset != null)
            {
                foreach (var subscene in s_AllSubScenes)
                {
                    if (subscene == null || subscene == this)
                        continue;

                    if (!subscene.IsInMainStage())
                        continue;

                    if (subscene.SceneAsset == SceneAsset)
                    {
                        if (logWarning)
                            UnityEngine.Debug.LogWarning($"Sub Scenes can not reference the same scene ('{EditableScenePath}') multiple times.", this);
                        return true;
                    }
                }
            }
            return false;
        }

        void OnValidate()
        {
            // Making sure we don't have a circular dependency
            if (gameObject.scene.path != EditingScene.path)
                _SceneGUID = AssetDatabaseCompatibility.PathToGUID(AssetDatabase.GetAssetPath(_SceneAsset));
            else
                _SceneGUID = default;

            // If the scene changed stop owning the old one
            if (_IsAddedToListOfAllSubScenes && _SceneAssetInListOfAllSubScenes != _SceneAsset)
            {
                var previousSceneAsset = RemoveFromListOfAllSubScenes();
                RemoveSceneEntities();
                AddDuplicateToListOfAllSubScenes(previousSceneAsset);
            }

            bool isDuplicate = IsDuplicateSubScene(true);

            // Only register when active. OnValidate can fire before OnEnable during scene
            // loading, and if the scene is torn down before activation, OnDisable never fires
            // to clean up the registration. OnEnable handles the initial registration.
            if (_SceneGUID != default && !isDuplicate && isActiveAndEnabled)
                SubSceneManager.Register(gameObject, new SubSceneDescription { SceneGuid = _SceneGUID });
            else
                SubSceneManager.Unregister(gameObject);

            if (isDuplicate && _IsAddedToListOfAllSubScenes)
            {
                RemoveFromListOfAllSubScenes();
                RemoveSceneEntities();
            }
            else if (!_IsAddedToListOfAllSubScenes && !isDuplicate && IsInMainStage() && isActiveAndEnabled)
            {
                AddToListOfAllSubScenes();
                if (_SceneGUID != default)
                    RebuildSceneEntities();
            }
            else if (_IsAddedToListOfAllSubScenes && IsInMainStage())
            {
                if (_SceneGUID != _AddedSceneGUID)
                    RebuildSceneEntities();
            }
        }

        internal static void OnBeforeAssemblyReload()
        {
            s_IsReloadingAssemblies = true;
        }

        void AddToListOfAllSubScenes()
        {
            _IsAddedToListOfAllSubScenes = true;
            _SceneAssetInListOfAllSubScenes = _SceneAsset;
            s_AllSubScenes.Add(this);
        }

        SceneAsset RemoveFromListOfAllSubScenes()
        {
            var ownedSceneAsset = _IsAddedToListOfAllSubScenes ? _SceneAssetInListOfAllSubScenes : null;
            _IsAddedToListOfAllSubScenes = false;
            _SceneAssetInListOfAllSubScenes = null;
            s_AllSubScenes.Remove(this);
            return ownedSceneAsset;
        }

        void AddDuplicateToListOfAllSubScenes(SceneAsset sceneAsset)
        {
            if (sceneAsset == null || s_IsReloadingAssemblies)
                return;

            foreach (var subScene in FindObjectsByType<SubScene>(FindObjectsInactive.Exclude))
            {
                if (subScene != this && subScene._SceneAsset == sceneAsset && subScene.isActiveAndEnabled && subScene.IsInMainStage())
                {
                    subScene.AddToListOfAllSubScenesAndLoad();
                    return;
                }
            }
        }

        void AddToListOfAllSubScenesAndLoad()
        {
            // OnValidate runs before OnEnable on a domain reload and may have already added us to
            // the list. Don't add a second time.
            if (!_IsAddedToListOfAllSubScenes)
                AddToListOfAllSubScenes();

            if (_SceneGUID == default(Hash128))
                return;

            if (!IsInMainStage())
                return;

            SubSceneManager.Register(gameObject, new SubSceneDescription { SceneGuid = SceneGUID });
            AddSceneEntities();
        }

        internal void RebuildSceneEntities()
        {
            RemoveSceneEntities();
            if (_SceneGUID != default)
                AddSceneEntities();
        }

        internal bool CanBeLoaded()
        {
            if (SceneAsset == null)
                return false;

            if (!_IsAddedToListOfAllSubScenes)
                return false;

            if (!IsInMainStage())
                return false;

            if (!isActiveAndEnabled)
                return false;

            return true;
        }

        internal bool IsInMainStage()
        {
            return !EditorUtility.IsPersistent(gameObject) && StageUtility.GetStageHandle(gameObject) == StageUtility.GetMainStageHandle();
        }

#endif

        /// <summary>
        /// Represents the GUID of the SceneAsset.
        /// </summary>
        public Hash128 SceneGUID => _SceneGUID;

        void OnEnable()
        {
#if UNITY_EDITOR
            if (IsDuplicateSubScene(true))
                return;

            // If this is an import worker, we do not want to initialise an Entity world
            if (AssetDatabaseCompatibility.IsAssetImportWorkerProcess())
            {
                // In this case we register it but don't load it
                AddToListOfAllSubScenes();
                return;
            }
#endif

            // Do not move the default initialization below the early out, it's important for the world to exist
            // if the Subscene gets assigned later, otherwise the change won't trigger an import/conversion.
            DefaultWorldInitialization.DefaultLazyEditModeInitialize();

#if UNITY_EDITOR
            AddToListOfAllSubScenesAndLoad();
#else
            AddSceneEntities();
#endif
        }

        void OnDisable()
        {
#if UNITY_EDITOR
            var ownedSceneAsset = RemoveFromListOfAllSubScenes();
            SubSceneManager.Unregister(gameObject);

            // We don't want to do any Entity work if we're in the worker
            if (AssetDatabaseCompatibility.IsAssetImportWorkerProcess())
                return;
#endif

            RemoveSceneEntities();

#if UNITY_EDITOR
            AddDuplicateToListOfAllSubScenes(ownedSceneAsset);
#endif
        }

        unsafe void AddSceneEntities()
        {
            // We've already loaded this scene, nothing to do. Both OnValidate and OnEnable can reach
            // here on a domain reload.
            if (_AddedSceneGUID == _SceneGUID)
                return;
            // If a different scene is still loaded we've got a bug — it should have been unloaded first.
            Assert.IsTrue(_AddedSceneGUID == default);
            Assert.IsFalse(_SceneGUID == default);

            var flags = AutoLoadScene ? 0 : SceneLoadFlags.DisableAutoLoad;
#if UNITY_EDITOR
            flags |= EditorApplication.isPlaying ? SceneLoadFlags.BlockOnImport : 0;
#else
            flags |= SceneLoadFlags.BlockOnImport;
#endif
            foreach (var world in World.All)
            {
                var sceneSystem = world.GetExistingSystem<SceneSystem>();

                var stateptr = world.Unmanaged.ResolveSystemState(sceneSystem);
                if (stateptr != null)
                {
                    var loadParams = new SceneSystem.LoadParameters
                    {
                        Flags = flags
                    };

                    var sceneEntity = SceneSystem.LoadSceneAsync(world.Unmanaged, _SceneGUID, loadParams);
                    stateptr->EntityManager.AddComponentData(sceneEntity, new SubSceneReference { SubScene = this });
                    _AddedSceneGUID = _SceneGUID;
                }
            }
        }

        unsafe void RemoveSceneEntities()
        {
            if (_AddedSceneGUID != default)
            {
                var sceneGUID = _AddedSceneGUID;
                _AddedSceneGUID = default;

                // Iterate backwards to be safe against removals from the list
                for (int i = World.s_AllWorlds.Count - 1; i >= 0; --i)
                {
                    var world = World.s_AllWorlds[i];
                    if (!world.IsCreated)
                        continue;

                    var sceneSystem = world.GetExistingSystem<SceneSystem>();

                    var stateptr = world.Unmanaged.ResolveSystemState(sceneSystem);
                    if (stateptr != null)
                    {
                        var streamingSystem = world.GetExistingSystemManaged<SceneSectionStreamingSystem>();
                        if (streamingSystem != null)
                            streamingSystem.CancelOperationsForScene(sceneGUID);

                        SceneSystem.UnloadScene(world.Unmanaged, sceneGUID, SceneSystem.UnloadParameters.DestroyMetaEntities);
                    }
                }
            }
        }

        void UnloadScene()
        {
#if UNITY_EDITOR
            var scene = EditingScene;
            if (scene.IsValid() && !IsSceneAssetReferencedByOtherSubScene(_SceneAsset))
            {
                // If there is only one scene left in the editor, we create a new empty scene
                // before unloading this sub scene
                if (SceneManager.loadedSceneCount == 1 && !EditorApplication.isPlaying)
                {
                    Debug.Log("Unloading last scene, creating new scene");
                    EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Additive);
                }

                SceneManager.UnloadSceneAsync(scene);
            }
#endif
        }

#if UNITY_EDITOR
        internal bool IsSceneAssetReferencedByOtherSubScene(SceneAsset sceneAsset)
        {
            foreach (var subScene in FindObjectsByType<SubScene>(FindObjectsInactive.Include))
            {
                if (subScene != this && subScene.IsInMainStage() && subScene.SceneAsset == sceneAsset)
                    return true;
            }
            return false;
        }
#endif

        private void OnDestroy()
        {
            UnloadScene();
        }
    }
}
