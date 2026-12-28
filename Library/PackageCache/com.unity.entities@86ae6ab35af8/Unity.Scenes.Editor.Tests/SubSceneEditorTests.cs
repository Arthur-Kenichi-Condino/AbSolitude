using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.Hierarchy;
using Unity.Hierarchy.Editor;
using Unity.Scenes;
using Unity.Scenes.Editor;
using Unity.Scenes.Editor.Tests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SubSceneEditorTests
{
    string m_TempAssetDir;

    [OneTimeSetUp]
    public void SetUp()
    {
        var guid = AssetDatabase.CreateFolder("Assets", nameof(SubSceneEditorTests));
        m_TempAssetDir = AssetDatabase.GUIDToAssetPath(guid);
    }

    [TearDown]
    public void TearDown()
    {
        // Triggers OnDisable on SubScenes, removing them from the static AllSubScenes list
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        AssetDatabase.DeleteAsset(m_TempAssetDir);
    }

    static bool IsInAllSubScenes(SubScene subScene)
    {
        foreach (var s in SubScene.AllSubScenes)
        {
            if (s == subScene)
                return true;
        }
        return false;
    }

    SubScene CreateSubScene(string subSceneName, string parentSceneName, InteractionMode interactionMode = InteractionMode.AutomatedAction, SubSceneContextMenu.NewSubSceneMode mode = SubSceneContextMenu.NewSubSceneMode.MoveSelectionToScene)
    {
        var mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        EditorSceneManager.SetActiveScene(mainScene);

        var path = Path.Combine(m_TempAssetDir, $"{parentSceneName}.unity");
        EditorSceneManager.SaveScene(mainScene, path);

        var go = new GameObject();
        go.name = subSceneName;
        Selection.activeGameObject = go;

        var args = new SubSceneContextMenu.NewSubSceneArgs
        {
            target = go,
            newSubSceneMode = mode
        };
        return SubSceneContextMenu.CreateNewSubScene(go.name, args, interactionMode);
    }

    [Test]
    public void CreateEmptySubScene()
    {
        Assert.DoesNotThrow(() => CreateSubScene("EmptySubScene", "ParentScene", InteractionMode.AutomatedAction, SubSceneContextMenu.NewSubSceneMode.EmptyScene));
    }

    [Test]
    public void MissingSubSceneFolder()
    {
        Assert.DoesNotThrow(() => CreateSubScene("SubScene", "whatever"));
    }

    [Test]
    public void ExistingSubSceneFolder()
    {
        Directory.CreateDirectory(Path.Combine(m_TempAssetDir, "MatchingCapitalization"));
        Assert.DoesNotThrow(() => CreateSubScene("SubScene", "MatchingCapitalization"));
    }

    [Test]
    public void WrongCapitalizationSubSceneFolder()
    {
        Directory.CreateDirectory(Path.Combine(m_TempAssetDir, "LOWERCASE"));
        Assert.DoesNotThrow(() =>  CreateSubScene("SubScene", "lowercase"));
    }

    [Test]
    [UnityPlatform(exclude = new[] { RuntimePlatform.OSXEditor })] // Unstable - see https://jira.unity3d.com/browse/UUM-151476
    public void InvalidFileNameCharInGameObjectNameThrows()
    {
        Assert.Throws<ArgumentException>(
            () => { CreateSubScene("SubScene/Something:", "ParentScene"); }
            , "Invalid file characters should be handled gracefully");
    }

    [Test]
    public void EmptySubSceneNameThrows()
    {
        Assert.Throws<ArgumentException>(
            () => { CreateSubScene("", "ParentScene"); }
            , "Empty SubScene name is handled gracefully");
    }

    [Test]
    public void MissingSceneForSubScene_GetSceneName_ReturnsEmptyString()
    {
        var go = new GameObject();
        var subscene = go.AddComponent<SubScene>();
        Assert.IsNull(subscene.SceneAsset);
        Assert.AreEqual(string.Empty, subscene.SceneName);
    }

    [Test]
    [UnityPlatform(exclude = new[] { RuntimePlatform.OSXEditor })] // Unstable - see https://jira.unity3d.com/browse/UUM-151476
    public void LeadingAndTrailingWhiteSpacesAreTrimmedFromSubSceneName()
    {
        string subSceneName = " SubScene ";
        SubScene subSceneComponent = CreateSubScene(subSceneName, "ParentScene");
        Assert.IsTrue(subSceneComponent.EditingScene.IsValid(), "Leading and trailing white spaces should be trimmed before creating the Scene asset file");
        Assert.AreEqual(subSceneComponent.EditingScene.name, subSceneName.Trim(), "Leading and trailing white spaces should be trimmed before creating the Scene asset file");
    }

    [Test]
    public void OverwritingExistingSceneFilesArePrevented()
    {
        Assert.IsTrue(CreateSubScene("SubScene", "SameParentScene").EditingScene.IsValid(), "First SubScene should be created");
        Assert.Throws<ArgumentException>(
            () => { CreateSubScene("SubScene", "SameParentScene"); }
            , "Trying to create a SubScene with same path as an exising SubScene should be prevented");
    }

    [Test]
    public void RemovingSceneAssetReferenceUnloadsScene()
    {
        var subsceneComponent = CreateSubScene("SubSceneToUnload", "ParentScene");
        Assert.IsTrue(subsceneComponent.EditingScene.isLoaded);

        subsceneComponent.SceneAsset = null;
        Assert.IsFalse(subsceneComponent.EditingScene.isLoaded, "The loaded sub scene should have been unloaded since it is no longer shown in the Hierarchy");
    }

    [Test]
    public void CreateSubSceneFromSelectionKeepsSiblingIndexInHierarchy()
    {
        var mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        EditorSceneManager.SetActiveScene(mainScene);

        var path = Path.Combine(m_TempAssetDir, "ParentScene.unity");
        EditorSceneManager.SaveScene(mainScene, path);

        var go1 = new GameObject("go1");
        var go2 = new GameObject("go2");
        var go3 = new GameObject("go3");

        var siblingIndex = go2.transform.GetSiblingIndex();

        Selection.activeGameObject = go2;

        var args = new SubSceneContextMenu.NewSubSceneArgs
        {
            target = Selection.activeGameObject,
            newSubSceneMode = SubSceneContextMenu.NewSubSceneMode.MoveSelectionToScene
        };
        var subsceneComponent = SubSceneContextMenu.CreateNewSubScene(args.target.name, args, InteractionMode.AutomatedAction);

        Assert.AreEqual(siblingIndex, subsceneComponent.transform.GetSiblingIndex(), "The resulting SubScene GameObject should have the sibling order in the Hierarchy as the input GameObject.");
    }

    [Test]
    public void CreatingSubSceneFromPartialPrefabInstanceIsNotAllowed()
    {
        var mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        EditorSceneManager.SetActiveScene(mainScene);

        var path = Path.Combine(m_TempAssetDir, "ParentScene.unity");
        EditorSceneManager.SaveScene(mainScene, path);

        var go1 = new GameObject("go1");
        var go2 = new GameObject("go2");
        var go3 = new GameObject("go3");
        go2.transform.parent = go1.transform;
        go3.transform.parent = go2.transform;
        PrefabUtility.SaveAsPrefabAssetAndConnect(go1, m_TempAssetDir + "/TestPrefab.prefab", InteractionMode.AutomatedAction);

        Selection.activeGameObject = go2;
        var args = new SubSceneContextMenu.NewSubSceneArgs
        {
            target = Selection.activeGameObject,
            newSubSceneMode = SubSceneContextMenu.NewSubSceneMode.MoveSelectionToScene
        };

        Assert.Throws<ArgumentException>(
            () => { SubSceneContextMenu.CreateNewSubScene(args.target.name, args, InteractionMode.AutomatedAction); }
            , "Creating a SubScene from a partial Prefab selection should fail");
    }

    [Test]
    public void CreateSubSceneSupportsUndo()
    {
        var subSceneComponent = CreateSubScene("SubSceneToUndo", "ParentScene", InteractionMode.UserAction);
        Assert.IsTrue(subSceneComponent.EditingScene.isLoaded);

        var rootTransform = subSceneComponent.EditingScene.GetRootGameObjects()[0];
        Assert.IsNotNull(rootTransform, "SubScene should have a root GameObject");
        Assert.IsTrue(rootTransform.gameObject.scene.isSubScene, "The GameObject should now live in a SubScene");
        Assert.AreEqual(subSceneComponent.EditingScene, rootTransform.gameObject.scene);

        Undo.PerformUndo();
        Assert.IsTrue(subSceneComponent == null, "The SubScene component should have been destroyed as part of Undo");
        Assert.IsNotNull(rootTransform, "The root should still be valid after Undo");
        Assert.IsFalse(rootTransform.gameObject.scene.isSubScene, "The GameObject moved to the SubScene should now be back in the parent scene");
    }

    [Test]
    public void SubSceneAssetSavedToNewAssetPath_WillFixUpItsSceneAssetReference()
    {
        var mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var path = Path.Combine(m_TempAssetDir, "MainScene_SavedAs.unity");
        EditorSceneManager.SaveScene(mainScene, path);

        var subSceneComponent = SubSceneTestsHelper.CreateSubSceneInSceneFromObjects("SubScene1", true, mainScene, () =>
        {
            var go = new GameObject("GameObject1");
            return new List<GameObject> { go };
        });

        var subScenePath = subSceneComponent.EditableScenePath;
        var dir = Path.GetDirectoryName(subScenePath);
        var ext = Path.GetExtension(subScenePath);
        var newPath = Path.Combine(dir, "SubScene2" + ext);
        newPath = newPath.Replace("\\", "/");

        Assert.IsFalse(subSceneComponent.gameObject.scene.isDirty);

        // Save scene to a new path (Simulating File -> Save As menu item for an SubScene set as the Active Scene)
        var subScene = subSceneComponent.EditingScene;
        EditorSceneManager.SaveScene(subScene, newPath, /*saveAsCopy =*/ false);

        Assert.IsTrue(subSceneComponent.gameObject.scene.isDirty);
        var canBeFoundScene = SceneManager.GetSceneByPath(newPath);
        Assert.IsTrue(canBeFoundScene.IsValid());
        Assert.IsTrue(!string.IsNullOrEmpty(subSceneComponent.EditingScene.path), "The SubScene lost its editing scene after it was saved to a new path. This will break authoring.");
        Assert.AreEqual(canBeFoundScene.path, subSceneComponent.EditingScene.path);
        Assert.IsNotNull(subSceneComponent.EditingScene.GetRootGameObjects()[0]);
    }

    [Test]
    public void SubScene_CircularDependency_IsPreventedInOnValidate()
    {
        // Create a main scene
        var mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var path = Path.Combine(m_TempAssetDir, "CircularDependencyTest.unity");
        EditorSceneManager.SaveScene(mainScene, path);

        // Create a SubScene
        var subSceneGO = new GameObject("SubScene");
        var subSceneComponent = subSceneGO.AddComponent<SubScene>();

        // Try to set the SceneAsset to the same scene the SubScene GameObject is in (circular dependency)
        var mainSceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        subSceneComponent.SceneAsset = mainSceneAsset;

        // The GUID should be reset to default to prevent circular dependency
        Assert.That(subSceneComponent.SceneGUID, Is.EqualTo(default(Unity.Entities.Hash128)),
            "SceneGUID should be default when circular dependency is detected");
    }

    [Test, Description("UUM-144079: Clearing SceneAsset left stale SubSceneManager registration until OnDisable")]
    public void ClearingSceneAsset_OnEnabledSubScene_UnregistersFromSubSceneManager()
    {
        var subScene = CreateSubScene("SubSceneToUnregister", "ParentSceneForUnregister");

        Assert.That(SubSceneManager.IsSubScene(subScene.gameObject), Is.True,
            "SubScene should be registered in SubSceneManager after creation");

        subScene.SceneAsset = null;

        Assert.That(SubSceneManager.IsSubScene(subScene.gameObject), Is.False,
            "SubScene should be unregistered from SubSceneManager immediately when SceneAsset is cleared");
    }

    [Test, Description("UUM-144079: Circular dependency left stale SubSceneManager registration")]
    public void SubScene_UnregistersFromSubSceneManager_AfterCircularDependency()
    {
        var mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var path = Path.Combine(m_TempAssetDir, "CircularDependencyUnregisterTest.unity");
        EditorSceneManager.SaveScene(mainScene, path);

  		var subSceneGO = new GameObject("SubScene");
  		var subSceneComponent = subSceneGO.AddComponent<SubScene>();

  		var otherPath = Path.Combine(m_TempAssetDir, "OtherCircularDependencyUnregisterTest.unity");
  		var otherScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
  		EditorSceneManager.SaveScene(otherScene, otherPath);
  		var otherSceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(otherPath);
  		subSceneComponent.SceneAsset = otherSceneAsset;
  		Assert.That(SubSceneManager.IsSubScene(subSceneGO), Is.True, "Should be registered before circular assignment");

  		var mainSceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
  		subSceneComponent.SceneAsset = mainSceneAsset;

  		Assert.That(subSceneComponent.SceneGUID, Is.EqualTo(default(Unity.Entities.Hash128)), "SceneGUID should be default when circular dependency is detected");
  		Assert.That(SubSceneManager.IsSubScene(subSceneGO), Is.False, "SubScene should be unregistered when circular dependency is detected");
    }

    [Test, Description("UUM-142972: Duplicate SubScenes referencing the same SceneAsset caused a crash")]
    public void DuplicateSubScene_IsNotRegistered_AndLogsWarning()
    {
        var subScene1 = CreateSubScene("SubScene1", "ParentSceneForDuplicate");
        var sceneAsset = subScene1.SceneAsset;

        Assert.That(SubSceneManager.IsSubScene(subScene1.gameObject), Is.True,
            "First SubScene should be registered");
        Assert.IsTrue(IsInAllSubScenes(subScene1),
            "First SubScene should be in AllSubScenes");

        var duplicateGO = new GameObject("DuplicateSubScene");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicateSubScene = duplicateGO.AddComponent<SubScene>();
        duplicateSubScene.SceneAsset = sceneAsset;

        Assert.That(SubSceneManager.IsSubScene(duplicateGO), Is.False,
            "Duplicate SubScene should not be registered with SubSceneManager");
        Assert.IsFalse(IsInAllSubScenes(duplicateSubScene),
            "Duplicate SubScene should not be in AllSubScenes");
        Assert.IsTrue(IsInAllSubScenes(subScene1),
            "Original SubScene should still be in AllSubScenes");
    }

    [Test, Description("UUM-154590: Destroying a duplicate SubScene closed the editing scene of the original SubScene and lost its unsaved changes")]
    public void DestroyingDuplicateSubScene_KeepsOriginalEditingSceneOpen()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForDestroyDuplicate");
        var editingScene = subScene.EditingScene;
        Assert.IsTrue(editingScene.isLoaded);

        EditorSceneManager.MarkSceneDirty(editingScene);

        var duplicateGO = new GameObject("DuplicateSubScene");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicateSubScene = duplicateGO.AddComponent<SubScene>();
        duplicateSubScene.SceneAsset = subScene.SceneAsset;

        UnityEngine.Object.DestroyImmediate(duplicateGO);

        Assert.IsTrue(editingScene.isLoaded, "The original SubScene's editing scene should stay open");
        Assert.IsTrue(editingScene.isDirty, "The unsaved changes in the editing scene should be kept");
    }

    [Test, Description("When we have a duplicate SubScene and destroy the original, the duplicate should now act as the original")]
    public void DestroyingOriginalSubScene_TransfersEditingSceneToDuplicate()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForDestroyOriginal");
        var editingScene = subScene.EditingScene;
        Assert.IsTrue(editingScene.isLoaded);

        EditorSceneManager.MarkSceneDirty(editingScene);

        var duplicateGO = new GameObject("DuplicateSubScene");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicateSubScene = duplicateGO.AddComponent<SubScene>();
        duplicateSubScene.SceneAsset = subScene.SceneAsset;

        UnityEngine.Object.DestroyImmediate(subScene);

        Assert.IsTrue(IsInAllSubScenes(duplicateSubScene), "After the original has been deleted, the duplicate should take its place");
        Assert.IsTrue(editingScene.isLoaded, "The original SubScene's editing scene should stay open");
        Assert.IsTrue(editingScene.isDirty, "The unsaved changes in the editing scene should be kept");
    }

    [Test, Description("When we have a disabled duplicate SubScene and destroy the original the scene should stay open (same behaviour as disabling the original)")]
    public void DestroyingOriginalSubScene_WithDuplicatesDisabled_KeepsSceneOpen()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForDestroyOriginalWithDisabled");
        var editingScene = subScene.EditingScene;
        Assert.IsTrue(editingScene.isLoaded);

        EditorSceneManager.MarkSceneDirty(editingScene);

        var duplicateGO = new GameObject("DuplicateSubScene");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicateSubScene = duplicateGO.AddComponent<SubScene>();
        duplicateSubScene.SceneAsset = subScene.SceneAsset;
        duplicateGO.SetActive(false);

        UnityEngine.Object.DestroyImmediate(subScene);

        Assert.IsTrue(editingScene.isLoaded, "The original SubScene's editing scene should stay open");
        Assert.IsTrue(editingScene.isDirty, "The unsaved changes in the editing scene should be kept");
    }

    [Test, Description("When we have a duplicate SubScene and disable the original, the duplicate should now act as the original")]
    public void DisablingOriginalSubScene_TransfersEditingSceneToDuplicate()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForDisableOriginal");
        var editingScene = subScene.EditingScene;
        Assert.IsTrue(editingScene.isLoaded);

        EditorSceneManager.MarkSceneDirty(editingScene);

        var duplicateGO = new GameObject("DuplicateSubScene");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicateSubScene = duplicateGO.AddComponent<SubScene>();
        duplicateSubScene.SceneAsset = subScene.SceneAsset;

        subScene.gameObject.SetActive(false);

        Assert.IsTrue(IsInAllSubScenes(duplicateSubScene), "After the original has been disabled, the duplicate should take its place");
        Assert.IsTrue(editingScene.isLoaded, "The original SubScene's editing scene should stay open");
        Assert.IsTrue(editingScene.isDirty, "The unsaved changes in the editing scene should be kept");

        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        subScene.gameObject.SetActive(true);

        Assert.IsFalse(IsInAllSubScenes(subScene), "After it has been disabled, the duplicate should have taken its place");
    }

    [Test, Description("A duplicate SubScene on a GameObject that has never been active still references the scene, so destroying the original keeps the scene open")]
    public void DestroyingOriginalSubScene_WithNeverEnabledDuplicate_KeepsSceneOpen()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForDestroyOriginalWithNeverEnabled");
        var editingScene = subScene.EditingScene;
        Assert.IsTrue(editingScene.isLoaded);

        EditorSceneManager.MarkSceneDirty(editingScene);

        var duplicateGO = new GameObject("DuplicateSubScene");
        duplicateGO.SetActive(false);
        var duplicateSubScene = duplicateGO.AddComponent<SubScene>();
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        duplicateSubScene.SceneAsset = subScene.SceneAsset;

        UnityEngine.Object.DestroyImmediate(subScene);

        Assert.IsTrue(editingScene.isLoaded, "The original SubScene's editing scene should stay open");
        Assert.IsTrue(editingScene.isDirty, "The unsaved changes in the editing scene should be kept");
    }

    [Test, Description("Destroying a duplicate SubScene that has never been active gets no OnDestroy, so the editing scene it kept open is closed by SubSceneUtility")]
    public void DestroyingNeverEnabledDuplicate_AfterOriginal_ClosesEditingScene()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForDestroyNeverEnabledDuplicate");
        var editingScene = subScene.EditingScene;
        Assert.IsTrue(editingScene.isLoaded);

        var duplicateGO = new GameObject("DuplicateSubScene");
        duplicateGO.SetActive(false);
        var duplicateSubScene = duplicateGO.AddComponent<SubScene>();
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        duplicateSubScene.SceneAsset = subScene.SceneAsset;

        UnityEngine.Object.DestroyImmediate(subScene);
        Assert.IsTrue(editingScene.isLoaded, "The duplicate still references the editing scene, so it should stay open");

        UnityEngine.Object.DestroyImmediate(duplicateGO);
        Unity.Scenes.SubSceneUtility.CloseUnreferencedSubScenes();

        Assert.IsFalse(editingScene.isLoaded, "No SubScene references the editing scene anymore, so it should be closed");
    }

    [Test, Description("When the original SubScene is destroyed and there are several enabled duplicates, exactly one duplicate should take its place")]
    public void DestroyingOriginalSubScene_WithTwoDuplicates_TransfersToOneDuplicate()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForDestroyOriginalWithTwoDuplicates");
        var sceneAsset = subScene.SceneAsset;

        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicate1 = new GameObject("DuplicateSubScene1").AddComponent<SubScene>();
        duplicate1.SceneAsset = sceneAsset;

        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicate2 = new GameObject("DuplicateSubScene2").AddComponent<SubScene>();
        duplicate2.SceneAsset = sceneAsset;

        UnityEngine.Object.DestroyImmediate(subScene);

        var duplicate1IsInAllSubScenes = IsInAllSubScenes(duplicate1);
        var duplicate2IsInAllSubScenes = IsInAllSubScenes(duplicate2);
        Assert.IsTrue(duplicate1IsInAllSubScenes != duplicate2IsInAllSubScenes,
            $"Exactly one duplicate should take the original's place, but duplicate1 in AllSubScenes is {duplicate1IsInAllSubScenes} and duplicate2 in AllSubScenes is {duplicate2IsInAllSubScenes}");
    }

    [Test, Description("Changing the SceneAsset of the original SubScene through a SerializedObject, as the inspector and Paste Component Values do, transfers the scene to the duplicate")]
    public void ChangingOriginalSceneAssetThroughSerializedObject_TransfersToDuplicate()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForSerializedObjectChange");
        var sharedAsset = subScene.SceneAsset;

        var targetScenePath = Path.Combine(m_TempAssetDir, "SerializedObjectChangeTargetScene.unity");
        var targetScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SaveScene(targetScene, targetScenePath);
        EditorSceneManager.CloseScene(targetScene, true);
        var targetAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(targetScenePath);

        var duplicateGO = new GameObject("DuplicateSubScene");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicate = duplicateGO.AddComponent<SubScene>();
        duplicate.SceneAsset = sharedAsset;

        using (var serializedObject = new SerializedObject(subScene))
        {
            serializedObject.FindProperty("_SceneAsset").objectReferenceValue = targetAsset;
            serializedObject.ApplyModifiedProperties();
        }

        Assert.IsTrue(IsInAllSubScenes(subScene), "The original SubScene should own its new SceneAsset");
        Assert.IsTrue(IsInAllSubScenes(duplicate), "The duplicate should take over the SceneAsset the original no longer references");
        Assert.That(SubSceneManager.IsSubScene(duplicateGO), Is.True, "The duplicate should be registered with SubSceneManager");
    }

    [Test, Description("Undoing a SceneAsset change on the original SubScene leaves exactly one owner of the shared SceneAsset")]
    public void UndoingOriginalSceneAssetChange_LeavesOneOwner()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForUndoSceneAssetChange");
        var sharedAsset = subScene.SceneAsset;

        var targetScenePath = Path.Combine(m_TempAssetDir, "UndoSceneAssetChangeTargetScene.unity");
        var targetScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SaveScene(targetScene, targetScenePath);
        EditorSceneManager.CloseScene(targetScene, true);
        var targetAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(targetScenePath);

        var duplicateGO = new GameObject("DuplicateSubScene");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicate = duplicateGO.AddComponent<SubScene>();
        duplicate.SceneAsset = sharedAsset;

        Undo.IncrementCurrentGroup();
        using (var serializedObject = new SerializedObject(subScene))
        {
            serializedObject.FindProperty("_SceneAsset").objectReferenceValue = targetAsset;
            serializedObject.ApplyModifiedProperties();
        }
        Undo.FlushUndoRecordObjects();

        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        Undo.PerformUndo();

        Assert.That(subScene.SceneAsset, Is.EqualTo(sharedAsset), "Undo should restore the original SceneAsset");
        Assert.IsTrue(IsInAllSubScenes(duplicate), "The duplicate took over the shared SceneAsset and should keep it");
        Assert.IsFalse(IsInAllSubScenes(subScene), "The original SubScene is now the duplicate and should not be in AllSubScenes");
    }

    [Test, Description("Clearing the SceneAsset of a duplicate SubScene closed the editing scene of the original SubScene and lost its unsaved changes")]
    public void ClearingDuplicateSubSceneAsset_KeepsOriginalEditingSceneOpen()
    {
        var subScene = CreateSubScene("OriginalSubScene", "ParentSceneForClearDuplicate");
        var editingScene = subScene.EditingScene;
        Assert.IsTrue(editingScene.isLoaded);

        EditorSceneManager.MarkSceneDirty(editingScene);

        var duplicateGO = new GameObject("DuplicateSubScene");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicateSubScene = duplicateGO.AddComponent<SubScene>();
        duplicateSubScene.SceneAsset = subScene.SceneAsset;

        duplicateSubScene.SceneAsset = null;

        Assert.IsTrue(editingScene.isLoaded, "The original SubScene's editing scene should stay open");
        Assert.IsTrue(editingScene.isDirty, "The unsaved changes in the editing scene should be kept");
    }

    [Test, Description("UUM-142972 (PR #111448): A SubScene reassigned away from a duplicate to a distinct scene must re-register and be added back to AllSubScenes. Covers the OnValidate recovery branch added in commit 5aadbcc.")]
    public void FixingDuplicateSubScene_RestoresRegistration()
    {
        var subScene1 = CreateSubScene("SubScene1ForRecovery", "ParentSceneForRecovery");
        var sharedAsset = subScene1.SceneAsset;

        // Create a distinct target scene on disk without replacing the currently open main scene.
        var targetScenePath = Path.Combine(m_TempAssetDir, "RecoveryTargetScene.unity");
        var targetScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SaveScene(targetScene, targetScenePath);
        EditorSceneManager.CloseScene(targetScene, true);
        var targetAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(targetScenePath);

        // Make a duplicate that collides with subScene1.
        var duplicateGO = new GameObject("DuplicateToFix");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicate = duplicateGO.AddComponent<SubScene>();
        duplicate.SceneAsset = sharedAsset;
        Assert.IsFalse(IsInAllSubScenes(duplicate), "Duplicate should not be in AllSubScenes while it collides with SubScene1");

        // Fix the duplicate by pointing it at a distinct valid scene.
        duplicate.SceneAsset = targetAsset;

        Assert.IsTrue(IsInAllSubScenes(duplicate), "After being reassigned to a non-duplicate scene, the SubScene should be added back to AllSubScenes");
        Assert.That(SubSceneManager.IsSubScene(duplicateGO), Is.True, "After being reassigned to a non-duplicate scene, the SubScene should be registered with SubSceneManager");
    }

    [Test, Description("If a scene was a duplicate, but the original is changed to point to something else, the duplicate isn't a duplicate anymore and should be registered")]
    public void FixingOriginalDuplicateSubScene_RestoresRegistrationForBoth()
    {
        var subScene1 = CreateSubScene("SubScene1ForRecovery", "ParentSceneForRecovery2");
        var sharedAsset = subScene1.SceneAsset;

        // Create a distinct target scene on disk without replacing the currently open main scene.
        var targetScenePath = Path.Combine(m_TempAssetDir, "RecoveryTargetScene2.unity");
        var targetScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SaveScene(targetScene, targetScenePath);
        EditorSceneManager.CloseScene(targetScene, true);
        var targetAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(targetScenePath);

        // Make a duplicate that collides with subScene1.
        var duplicateGO = new GameObject("DuplicateToFix");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicate = duplicateGO.AddComponent<SubScene>();
        duplicate.SceneAsset = sharedAsset;
        Assert.IsFalse(IsInAllSubScenes(duplicate), "Duplicate should not be in AllSubScenes while it collides with SubScene1");

        // Fix the original by pointing it at a distinct valid scene.
        subScene1.SceneAsset = targetAsset;

        Assert.IsTrue(IsInAllSubScenes(subScene1), "After being reassigned to a non-duplicate scene, the SubScene should still be added back to AllSubScenes");
        Assert.IsTrue(IsInAllSubScenes(duplicate), "After the original changed this isn't a duplicate anymore, the SubScene should be added back to AllSubScenes");
        Assert.That(SubSceneManager.IsSubScene(duplicateGO), Is.True, "After it isn't a duplicate anymore, the SubScene should be registered with SubSceneManager");
    }

    [Test, Description("If a scene was a duplicate, but the original is changed to point to something else, the duplicate isn't a duplicate anymore and should be registered")]
    public void ChangeOriginalDuplicateSubSceneToOtherDuplicate_RestoresRegistrationForDuplicate()
    {
        var subScene1 = CreateSubScene("SubScene1ForRecovery", "ParentSceneForRecovery3");
        var sharedAsset = subScene1.SceneAsset;

        // Create a distinct target scene on disk without replacing the currently open main scene.
        var targetScenePath = Path.Combine(m_TempAssetDir, "RecoveryTargetScene2.unity");
        var targetScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SaveScene(targetScene, targetScenePath);
        EditorSceneManager.CloseScene(targetScene, true);
        var targetAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(targetScenePath);

        // Make a duplicate that collides with subScene1.
        var duplicateGO = new GameObject("DuplicateToFix");
        LogAssert.Expect(LogType.Warning, new Regex("can not reference the same scene.*multiple times"));
        var duplicate = duplicateGO.AddComponent<SubScene>();
        duplicate.SceneAsset = sharedAsset;
        Assert.IsFalse(IsInAllSubScenes(duplicate), "Duplicate should not be in AllSubScenes while it collides with SubScene1");

        // Reference the other scene
        var duplicateGO2 = new GameObject("WillBeDuplicate");
        var duplicate2 = duplicateGO2.AddComponent<SubScene>();
        duplicate2.SceneAsset = targetAsset;

        // Try to fix the original by pointing it at the other subscene
        subScene1.SceneAsset = targetAsset;

        Assert.IsFalse(IsInAllSubScenes(subScene1), "This is now a duplicate, it shouldn't be registered");
        Assert.IsTrue(IsInAllSubScenes(duplicate), "This isn't a duplicate anymore, it should be registered");
        Assert.That(SubSceneManager.IsSubScene(duplicateGO), Is.True, "After it isn't a duplicate anymore, the SubScene should be registered with SubSceneManager");
    }

    [Test, Description("UUM-143812: Undoing changes to SubScene GameObject triggered unregister/register cycle that left stale hierarchy mappings")]
    public void UndoSubSceneChange_WithChildren_DoesNotCorruptHierarchyState()
    {
        var mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var path = Path.Combine(m_TempAssetDir, "UndoSubSceneTest.unity");
        EditorSceneManager.SaveScene(mainScene, path);

        // Create a SubScene with child GameObjects
        var subScene = SubSceneTestsHelper.CreateSubSceneInSceneFromObjects("SubSceneWithChildren", true, mainScene, () =>
        {
            var parent = new GameObject("Parent");
            var child1 = new GameObject("Child1");
            var child2 = new GameObject("Child2");
            child1.transform.SetParent(parent.transform);
            child2.transform.SetParent(parent.transform);
            return new List<GameObject> { parent };
        });

        Assert.That(SubSceneManager.IsSubScene(subScene.gameObject), Is.True,
            "SubScene should be registered after creation");
        Assert.That(subScene.EditingScene.isLoaded, Is.True,
            "SubScene should be open for editing");

        // Make a change to the SubScene GameObject that will trigger OnValidate on undo
        Undo.RecordObject(subScene.gameObject, "Modify SubScene");
        subScene.gameObject.name = "SubSceneWithChildren_Modified";
        Undo.FlushUndoRecordObjects();

        // Perform undo - this triggers OnValidate which unregisters and re-registers the SubScene
        Undo.PerformUndo();

        // Verify SubScene is still properly registered (the fix ensures child mappings are cleaned up)
        Assert.That(SubSceneManager.IsSubScene(subScene.gameObject), Is.True,
            "SubScene should still be registered after undo");
        Assert.That(subScene.gameObject.name, Is.EqualTo("SubSceneWithChildren"),
            "SubScene name should be reverted");

        // Verify we can still access the editing scene and its children
        Assert.That(subScene.EditingScene.isLoaded, Is.True,
            "SubScene editing scene should still be loaded after undo");
        var rootObjects = subScene.EditingScene.GetRootGameObjects();
        Assert.That(rootObjects.Length, Is.EqualTo(1),
            "SubScene should have one root object");
        Assert.That(rootObjects[0].name, Is.EqualTo("Parent"),
            "Root object should be Parent");
        Assert.That(rootObjects[0].transform.childCount, Is.EqualTo(2),
            "Parent should have 2 children");
    }

    [Test, Description("UUM-154731: Disabling and enabling an open SubScene left its GameObjects without Hierarchy nodes")]
    public void OpenSubScene_DisabledThenEnabled_KeepsGameObjectsUnderSubSceneNode()
    {
        var mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var path = Path.Combine(m_TempAssetDir, "DisableEnableSubSceneTest.unity");
        EditorSceneManager.SaveScene(mainScene, path);

        var subScene = SubSceneTestsHelper.CreateSubSceneInSceneFromObjects("DisableEnableSubScene", true, mainScene, () =>
        {
            var go = new GameObject("Cube");
            return new List<GameObject> { go };
        });
        var cube = subScene.EditingScene.GetRootGameObjects()[0];

        using var hierarchy = new Hierarchy();
        hierarchy.GetOrCreateNodeTypeHandler<HierarchyGameObjectHandler>();
        hierarchy.Update();

        subScene.gameObject.SetActive(false);
        hierarchy.Update();

        subScene.gameObject.SetActive(true);
        hierarchy.Update();

        var subSceneNode = hierarchy.GetNodeFromEntityId(subScene.gameObject.GetEntityId());
        var cubeNode = hierarchy.GetNodeFromEntityId(cube.GetEntityId());
        Assert.That(subSceneNode, Is.Not.EqualTo(HierarchyNode.Null), "SubScene should have a node after being enabled again");
        Assert.That(hierarchy.Exists(cubeNode), Is.True, "GameObject in the open SubScene should still have a node");
        Assert.That(hierarchy.GetParent(cubeNode), Is.EqualTo(subSceneNode), "GameObject should be displayed under the SubScene node");
    }

    [Test, Description("UUM-148713: OnValidate registered a SubScene before OnEnable, leaking the registration when the scene was torn down before activation")]
    public void DisabledSubScene_IsNotRegistered_ViaOnValidate()
    {
        var mainScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var mainPath = Path.Combine(m_TempAssetDir, "OnValidateLeakMain.unity");
        EditorSceneManager.SaveScene(mainScene, mainPath);

        var targetPath = Path.Combine(m_TempAssetDir, "OnValidateLeakTarget.unity");
        var targetScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        EditorSceneManager.SaveScene(targetScene, targetPath);
        EditorSceneManager.CloseScene(targetScene, true);
        var targetAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(targetPath);

        var go = new GameObject("SubScene");
        go.SetActive(false);
        var subScene = go.AddComponent<SubScene>();
        subScene.SceneAsset = targetAsset;

        Assert.That(SubSceneManager.IsSubScene(go), Is.False,
            "Disabled SubScene should not be registered via OnValidate");

        go.SetActive(true);

        Assert.That(SubSceneManager.IsSubScene(go), Is.True,
            "SubScene should be registered after activation");
    }

}
