using AKCondinoO.Utilities;
using System.Threading;
using UnityEngine;
namespace AKCondinoO.Bootstrap{
    ///<summary>
    ///  AI: software não é uma escultura em pedra. É mais parecido com:
    /// um jardim que você mantém ao longo do tempo. Você poda, ajusta, melhora.
    ///  Main:
    ///  - Entry point real do runtime
    ///  - Responsável por inicializar sistemas globais
    ///  - Controla ciclo de vida de threads
    ///  - Coordena Singletons
    ///  - Atualiza manualmente sistemas no Update
    ///</summary>
    [DefaultExecutionOrder(-100000)]
    internal class Main:MonoSingleton<Main>{
     private static int mainThreadId=0;
     internal static bool isMainThread=>mainThreadId!=0&&Thread.CurrentThread.ManagedThreadId==mainThreadId;
     [SerializeField]private int workerCount=8;
     [SerializeField]ActiveZone activeZonePrefab;
     [SerializeField]private bool debugFlushLogsDebugMessages=false;
     [SerializeField]private bool debugToggleAllLogsDebugMessages=false;
     [SerializeField]private bool debugFeedClassArrayToLogsDebugMessages=false;
     [SerializeField]private string[]debugClassArrayToLogsDebugMessages;
     [SerializeField]private bool debugCreateActiveZone=false;
     [SerializeField]private ulong debugCreateActiveZoneClientId=1u;
     [SerializeField]private Vector3 debugCreateActiveZonePos=new(16,128,16);
        protected override void Awake(){
         mainThreadId=Thread.CurrentThread.ManagedThreadId;
         Logs.isPlaying=Application.isPlaying;
         base.Awake();
         if(singleton==this){
         }
        }
        void Start(){
         if(singleton==this){
          Logs.Debug(()=>"...hello, World! I'm alive! :D");
          Pool.MultithreadedReturnDispatcher.Initialize();
          ThreadDispatcher.Initialize(workerCount<=0?null:workerCount);
          ActiveZone.EnsureExists(activeZonePrefab);
          SingletonManager.InitializeAll();
          SingletonManager.OnInitializedAll();
          ActiveZone.InitializeAny();
         }
        }
        protected override void OnDestroy(){
         if(singleton==this){
          SingletonManager.PreShutdownAll();
          ThreadDispatcher.Shutdown();
          ThreadDispatcher.FlushCompleted(true);
          SingletonManager.ShutdownAll();
          ActiveZone.ShutdownAny();
          Pool.MultithreadedReturnDispatcher.Shutdown();
          LeastRecentlyUsedCache.Shutdown();
          Logs.isPlaying=false;
         }
         base.OnDestroy();
        }
        public override void Initialize(){
         base.Initialize();
         if(this!=null){
         }
        }
        public override void Shutdown(){
         if(this!=null){
         }
         Logs.Debug(()=>"...good night, World. :)");
         base.Shutdown();
        }
        void Update(){
         if(debugFlushLogsDebugMessages){
          Logs.OnDebugFlush();
          debugFlushLogsDebugMessages=false;
         }
         if(debugToggleAllLogsDebugMessages){
          Logs.enableAll=!Logs.enableAll;
          debugToggleAllLogsDebugMessages=false;
         }
         if(debugFeedClassArrayToLogsDebugMessages){
          debugFeedClassArrayToLogsDebugMessages=false;
          foreach(string className in debugClassArrayToLogsDebugMessages){
           Logs.Enable(className);
          }
         }
         if(debugCreateActiveZone){
          debugCreateActiveZone=false;
          ActiveZone.OnAddZoneFor(debugCreateActiveZoneClientId,activeZonePrefab);
          ActiveZone.InitializeAny();
          ActiveZone.zones[debugCreateActiveZoneClientId].transform.position=debugCreateActiveZonePos;
         }
         ThreadDispatcher.FlushCompleted();
         ActiveZone.ManualUpdateTransformAll();
         SingletonManager.ManualUpdateAll();
        }
    }
}