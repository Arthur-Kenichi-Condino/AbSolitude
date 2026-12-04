using AKCondinoO.SimActors.SimInteractions;
using UnityEngine;
using static AKCondinoO.SimObjects.Book;
using static AKCondinoO.SimObjects.SimObject;
namespace AKCondinoO.SimObjects{
    [CreateAssetMenu(menuName="AKCondinoO/Sims/Interactions/Definitions/Book")]
    internal class BookInteractions:InteractableInteractions{
        internal override void Register(){
         InteractionDefinitions.RegisterInteraction<Book,ToggleInstance>(()=>new ToggleDefinition(),true);
        }
    }
}