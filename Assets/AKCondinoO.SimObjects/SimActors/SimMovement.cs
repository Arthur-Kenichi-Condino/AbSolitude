using AKCondinoO.Bootstrap;
using AKCondinoO.SimActors.SimInteractions;
using UnityEngine;
using UnityEngine.AI;
using static AKCondinoO.SimActors.SimActor;
namespace AKCondinoO.SimActors{
    [CreateAssetMenu(menuName="AKCondinoO/Sims/Control/SimMovement")]
    internal class SimMovement:SimDescriptionElement{
     [SerializeField]protected float canTeleportAfterSeconds=10f;
     protected CharacterController simCharacterController;
     protected NavMeshAgent simNavMeshAgent;
        internal override SimDescriptionElement InstancedFor(SimDescription simDescription){
         var instance=base.InstancedFor(simDescription)as SimMovement;
         return instance;
        }
        internal override void InitializeRuntime(SimDescription simDescription){
         base.InitializeRuntime(simDescription);
         simCharacterController=sim.simCharacterController;
         simNavMeshAgent=sim.simNavMeshAgent;
         moveVector=Vector3.zero;
         verticalMotion=0;
         movementDelta=Vector3.zero;
         shouldTeleportTimer=0f;
        }
     private Vector3 moveVector;
     private float verticalMotion;
     internal Vector3 movementDelta;
     internal float shouldTeleportTimer;
        internal virtual void OnTick(SimActor sim){
         if(sim.simNavMeshAgentState.NotFollowingPath()){
          ref var ctx=ref sim.navMeshAgentPathContext;
          if(ctx.isNavigationRequested){
           shouldTeleportTimer+=Time.deltaTime;
           if(shouldTeleportTimer>=canTeleportAfterSeconds){
            if(sim.simNavMeshAgentState.RouteFail()||
             sim.simNavMeshAgentState.Halted()
            ){
             if(Teleport(ctx.desiredDestination)){
              shouldTeleportTimer=0f;
             }
            }
           }
          }else{
           shouldTeleportTimer=0f;
          }
         }else{
          shouldTeleportTimer=0f;
         }
         var controller=simCharacterController;
         if(sim.doInitialization){
          controller.transform.localPosition=Vector3.zero;
          controller.enabled=true;
          controller.Move(Vector3.zero);
         }
         float dt=Mathf.Min(Time.deltaTime,0.02f);
         //Logs.Debug(()=>"dt:"+dt);
         if(!simNavMeshAgent.enabled){
          if(controller.isGrounded){
           if(controller.velocity.y<0f){
            verticalMotion=-controller.height*0.5f;
           }
          }else{
           if(!sim.noGround){
            verticalMotion+=Physics.gravity.y*dt;
           }
          }
          moveVector=new(0f,verticalMotion,0f);
          if(!sim.noGround){
           controller.Move(moveVector*dt);
           movementDelta=controller.transform.position-sim.transform.position;
           sim.transform.position=controller.transform.position;
           controller.transform.localPosition=Vector3.zero;
          }
         }else{
          sim.transform.position=simNavMeshAgent.transform.position;
          simNavMeshAgent.transform.localPosition=Vector3.zero;
         }
        }
        internal virtual bool Teleport(Vector3 worldPosition){
         var sim=this.sim;
         var controller=simCharacterController;
         var agent=simNavMeshAgent;
         if(sim==null){
          return false;
         }
         Vector3 originalPosition=sim.transform.position;
         bool agentEnabled=agent!=null&&agent.enabled;
         bool controllerEnabled=controller!=null&&controller.enabled;
         bool wasStopped=agentEnabled&&agent.isStopped;
         if(agentEnabled){
          agent.isStopped=true;
          agent.ResetPath();
         }
         if(controller!=null){
          controller.enabled=false;
         }
         sim.transform.position=worldPosition;
         if(controller!=null){
          controller.transform.position=worldPosition;
         }
         bool teleported=true;
         if(agentEnabled){
          teleported=agent.Warp(worldPosition);
         }
         if(!teleported){
          sim.transform.position=originalPosition;
          if(controller!=null){
           controller.transform.position=originalPosition;
          }
          if(agentEnabled){
           agent.Warp(originalPosition);
           agent.isStopped=wasStopped;
          }
          if(controller!=null){
           controller.enabled=controllerEnabled;
          }
          return false;
         }
         if(agentEnabled){
          agent.isStopped=wasStopped;
         }
         if(controller!=null){
          controller.enabled=controllerEnabled;
         }
         moveVector=Vector3.zero;
         verticalMotion=0f;
         movementDelta=Vector3.zero;
         return true;
        }
        internal virtual bool GoTo(Vector3 worldPosition){
         //Logs.Debug(()=>"worldPosition:"+worldPosition);
         var agent=simNavMeshAgent;
         ref var state=ref sim.simNavMeshAgentState;
         ref var ctx=ref sim.navMeshAgentPathContext;
         if(agent==null){
          return false;
         }
         if(state.Halted()){
          ctx.isNavigationRequested=true;
          ctx.desiredDestination=worldPosition;
          return true;
         }
         float tolerance=agent.stoppingDistance;
         if(ctx.isNavigationRequested&&
          (ctx.desiredDestination-worldPosition).sqrMagnitude<=tolerance*tolerance
         ){
          return true;
         }
         ctx.isNavigationRequested=true;
         if(IsSameDestinationRequested(worldPosition)){
          return true;
         }
         bool destinationRequested=simNavMeshAgent.SetDestination(worldPosition);
         ctx.hasDesiredDestination=true;
         ctx.desiredDestination=worldPosition;
         if(destinationRequested){
         }
         Logs.Debug(()=>"destinationRequested:"+destinationRequested);
         return destinationRequested;
        }
        bool IsSameDestinationRequested(Vector3 target){
         var agent=simNavMeshAgent;
         ref var state=ref sim.simNavMeshAgentState;
         ref var ctx=ref sim.navMeshAgentPathContext;
         float tolerance=agent.stoppingDistance;
         if(ctx.hasDesiredDestination){
          return IsDestination(target,tolerance);
         }
         return false;
        }
        internal bool IsDestination(Vector3 target,float tolerance){
         ref var ctx=ref sim.navMeshAgentPathContext;
         return(ctx.desiredDestination-target).sqrMagnitude<=tolerance*tolerance;
        }
    }
}