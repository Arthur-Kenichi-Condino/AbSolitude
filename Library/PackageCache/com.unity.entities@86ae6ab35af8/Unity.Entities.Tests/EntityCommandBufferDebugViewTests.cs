using System;
using NUnit.Framework;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Entities.Tests
{
    unsafe class EntityCommandBufferDebugViewTests : ECSTestsFixture
    {
        [SetUp]
        public override void Setup()
        {
            base.Setup();
        }

        [TearDown]
        public override void TearDown()
        {
            base.TearDown();
        }

        [Test]
        public void EntityCommandBufferDebugView_CreateEntity_ContainsExpectedData()
        {
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var ent = ecb.CreateEntity();
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.CreateEntity, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var createCmdView = cmdView as EntityCommandBuffer.CreateCommandView;
            Assert.IsFalse(createCmdView.EntityArchetype.Valid);
            Assert.AreEqual(1, createCmdView.EntityCount);
            Assert.AreEqual("Create Entity",createCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_CreateEntityFromArchetype_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var ent = ecb.CreateEntity(archetype);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.CreateEntity, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var createCmdView = cmdView as EntityCommandBuffer.CreateCommandView;
            Assert.AreEqual(archetype, createCmdView.EntityArchetype);
            Assert.AreEqual(1, createCmdView.EntityCount);
            Assert.AreEqual("Create Entity",createCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_Instantiate_ContainsExpectedData()
        {
            var prefab = m_Manager.CreateEntity(typeof(EcsTestData), typeof(Prefab));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var ent = ecb.Instantiate(prefab);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.InstantiateEntity, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(prefab, entityCmdView.Entity);
            Assert.AreEqual(1, entityCmdView.EntityCount);
            Assert.AreEqual("Instantiate Entity (count=1)",entityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_InstantiateToArray_ContainsExpectedData()
        {
            var count = 5;
            var prefab = m_Manager.CreateEntity(typeof(EcsTestData), typeof(Prefab));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            using var entities = CollectionHelper.CreateNativeArray<Entity>(count, World.UpdateAllocator.Handle);
            ecb.Instantiate(prefab, entities);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.InstantiateEntity, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(prefab, entityCmdView.Entity);
            Assert.AreEqual(count, entityCmdView.EntityCount);
            Assert.AreEqual("Instantiate Entity (count=5)",entityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_DestroyEntity_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.DestroyEntity(ent);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.DestroyEntity, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(1, entityCmdView.EntityCount);
            Assert.AreEqual("Destroy Entity",entityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddBuffer_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var buf = ecb.AddBuffer<EcsIntElement>(ent);
            buf.Add(17);
            buf.Add(23);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddBuffer, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var bufferCmdView = cmdView as EntityCommandBuffer.EntityBufferCommandView;
            var typeInfo = TypeManager.GetTypeInfo<EcsIntElement>();
            Assert.AreEqual(typeInfo.TypeIndex, bufferCmdView.ComponentTypeIndex);
            Assert.AreEqual(typeInfo.SizeInChunk, bufferCmdView.ComponentSize);
            Assert.AreEqual(2, bufferCmdView.BufferNode->TempBuffer.Length);
            Assert.AreEqual(typeInfo.BufferCapacity, bufferCmdView.BufferNode->TempBuffer.Capacity);
            Assert.AreEqual("Add Entity Buffer EcsIntElement",bufferCmdView.ToString());


            var contents = (int*)BufferHeader.GetElementPointer(&bufferCmdView.BufferNode->TempBuffer);
            Assert.AreEqual(17, contents[0]);
            Assert.AreEqual(23, contents[1]);
        }

        [Test]
        public void EntityCommandBufferDebugView_SetBuffer_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsIntElement));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var buf = ecb.SetBuffer<EcsIntElement>(ent);
            buf.Add(17);
            buf.Add(23);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.SetBuffer, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var bufferCmdView = cmdView as EntityCommandBuffer.EntityBufferCommandView;
            var typeInfo = TypeManager.GetTypeInfo<EcsIntElement>();
            Assert.AreEqual(typeInfo.TypeIndex, bufferCmdView.ComponentTypeIndex);
            Assert.AreEqual(typeInfo.SizeInChunk, bufferCmdView.ComponentSize);
            Assert.AreEqual(2, bufferCmdView.BufferNode->TempBuffer.Length);
            Assert.AreEqual(typeInfo.BufferCapacity, bufferCmdView.BufferNode->TempBuffer.Capacity);
            Assert.AreEqual("Set Entity Buffer EcsIntElement",bufferCmdView.ToString());

            var contents = (int*)BufferHeader.GetElementPointer(&bufferCmdView.BufferNode->TempBuffer);
            Assert.AreEqual(17, contents[0]);
            Assert.AreEqual(23, contents[1]);
        }


        [Test]
        public void EntityCommandBufferDebugView_AppendToBuffer_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsIntElement));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.AppendToBuffer(ent, new EcsIntElement { Value = 17 });
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AppendToBuffer, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;
            var typeInfo = TypeManager.GetTypeInfo<EcsIntElement>();
            Assert.AreEqual(typeInfo.TypeIndex, componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(sizeof(EcsIntElement), componentCmdView.ComponentSize);
            var actualValue = (EcsIntElement)componentCmdView.ComponentValue;
            Assert.AreEqual(17, actualValue.Value);
            Assert.AreEqual("Append EcsIntElement BufferElementData",componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddComponentWithValue_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity();
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var value = new EcsTestData { value = 17 };
            ecb.AddComponent(ent, value);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddComponent, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(sizeof(EcsTestData), componentCmdView.ComponentSize);
            Assert.AreEqual(value, (EcsTestData)componentCmdView.ComponentValue);
            Assert.AreEqual("Add EcsTestData Component",componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddComponent_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity();
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.AddComponent<EcsTestData>(ent);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddComponent, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(0, componentCmdView.ComponentSize);
            Assert.IsNull(componentCmdView.ComponentValue);
            Assert.AreEqual("Add EcsTestData Component",componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddComponentType_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity();
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.AddComponent(ent, ComponentType.ReadWrite<EcsTestData>());
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddComponent, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(0, componentCmdView.ComponentSize);
            Assert.IsNull(componentCmdView.ComponentValue);
            Assert.AreEqual("Add EcsTestData Component",componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddComponentTypes_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity();
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var componentTypes = new ComponentTypeSet(typeof(EcsTestData),
                typeof(EcsTestData2), typeof(EcsTestData3));
            ecb.AddComponent(ent, componentTypes);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddMultipleComponents, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var multiComponentCmdView = cmdView as EntityCommandBuffer.EntityMultipleComponentsCommandView;
            Assert.AreEqual(componentTypes.Length, multiComponentCmdView.TypeSet.Length);
            for (int i = 0; i < componentTypes.Length; ++i)
            {
                Assert.AreEqual(componentTypes.GetTypeIndex(i), multiComponentCmdView.TypeSet.GetTypeIndex(i));
            }

            Assert.AreEqual("Add 3 Components",multiComponentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddComponentForLinkedEntityGroup_ContainsExpectedData()
        {
            var rootEntity = m_Manager.CreateEntity(typeof(Prefab), typeof(LinkedEntityGroup));
            var array = m_Manager.CreateEntity(m_Manager.CreateArchetype(typeof(EcsTestData)), 10, World.UpdateAllocator.Handle);

            var linkedBuffer = m_Manager.AddBuffer<LinkedEntityGroup>(rootEntity);
            for (var i = 0; i < 10; i++)
            {
                linkedBuffer.Add(new LinkedEntityGroup {Value = array[i]});
            }

            var mask = m_Manager.CreateEntityQuery(ComponentType.ReadWrite<EcsTestData>()).GetEntityQueryMask();

            using EntityCommandBuffer ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.AddComponentForLinkedEntityGroup(rootEntity, mask, new EcsTestData2(42));
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddComponentLinkedEntityGroup, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(rootEntity, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;

            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData2>(), componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(sizeof(EcsTestData2), componentCmdView.ComponentSize);
            var actualValue = (EcsTestData2)componentCmdView.ComponentValue;
            Assert.AreEqual(42, actualValue.value0);
            Assert.AreEqual(42, actualValue.value1);
            Assert.AreEqual("Add EcsTestData2 Component for LinkedEntityGroup", componentCmdView.ToString());

            var maskCmdView = cmdView as EntityCommandBuffer.EntityQueryMaskCommandView;
            Assert.AreEqual(mask.Index, maskCmdView.Mask.Index);
            Assert.AreEqual(mask.Mask, maskCmdView.Mask.Mask);
            Assert.AreEqual("Add EcsTestData2 Component for LinkedEntityGroup", componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_SetComponentForLinkedEntityGroup_ContainsExpectedData()
        {
            var rootEntity = m_Manager.CreateEntity(typeof(Prefab), typeof(LinkedEntityGroup));
            var array = m_Manager.CreateEntity(m_Manager.CreateArchetype(typeof(EcsTestData)), 10, World.UpdateAllocator.Handle);

            var linkedBuffer = m_Manager.AddBuffer<LinkedEntityGroup>(rootEntity);
            for (var i = 0; i < 10; i++)
            {
                linkedBuffer.Add(new LinkedEntityGroup {Value = array[i]});
            }

            var mask = m_Manager.CreateEntityQuery(ComponentType.ReadWrite<EcsTestData>()).GetEntityQueryMask();

            var value = new EcsTestData { value = 42 };
            using EntityCommandBuffer ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.SetComponentForLinkedEntityGroup(rootEntity, mask, value);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.SetComponentLinkedEntityGroup, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(rootEntity, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;

            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(sizeof(EcsTestData), componentCmdView.ComponentSize);
            Assert.AreEqual(value, (EcsTestData)componentCmdView.ComponentValue);
            Assert.AreEqual("Set EcsTestData Component for LinkedEntityGroup", componentCmdView.ToString());

            var maskCmdView = cmdView as EntityCommandBuffer.EntityQueryMaskCommandView;
            Assert.AreEqual(mask.Index, maskCmdView.Mask.Index);
            Assert.AreEqual(mask.Mask, maskCmdView.Mask.Mask);
            Assert.AreEqual("Set EcsTestData Component for LinkedEntityGroup", componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_ReplaceComponentForLinkedEntityGroup_ContainsExpectedData()
        {
            var rootEntity = m_Manager.CreateEntity(typeof(Prefab), typeof(LinkedEntityGroup));
            var array = m_Manager.CreateEntity(m_Manager.CreateArchetype(typeof(EcsTestData)), 10,
                World.UpdateAllocator.Handle);

            var linkedBuffer = m_Manager.AddBuffer<LinkedEntityGroup>(rootEntity);
            for (var i = 0; i < 10; i++)
            {
                linkedBuffer.Add(new LinkedEntityGroup {Value = array[i]});
            }

            var value = new EcsTestData {value = 42};
            using EntityCommandBuffer ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.ReplaceComponentForLinkedEntityGroup(rootEntity, value);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.ReplaceComponentLinkedEntityGroup, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(rootEntity, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;

            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(sizeof(EcsTestData), componentCmdView.ComponentSize);
            Assert.AreEqual(value, (EcsTestData) componentCmdView.ComponentValue);
            Assert.AreEqual("Replace EcsTestData Component for LinkedEntityGroup", componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_SetComponentWithValue_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var value = new EcsTestData { value = 17 };
            ecb.SetComponent(ent, value);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.SetComponent, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(sizeof(EcsTestData), componentCmdView.ComponentSize);
            Assert.AreEqual(value, (EcsTestData)componentCmdView.ComponentValue);
            Assert.AreEqual("Set EcsTestData Component",componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_SetEntityEnabled_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.SetEnabled(ent, true);
            ecb.SetEnabled(ent, false);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(2, commands.Length);

            var enabledCommand = commands[0];
            Assert.AreEqual(ECBCommand.SetEntityEnabled, enabledCommand.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, enabledCommand.SortKey);

            var enabledEntityCmdView = enabledCommand as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, enabledEntityCmdView.Entity);
            Assert.AreEqual(0, enabledEntityCmdView.EntityCount);

            var enabledCmdView = enabledCommand as EntityCommandBuffer.EntityEnabledCommandView;
            Assert.AreEqual(1, enabledCmdView.IsEnabled);
            Assert.AreEqual($"Set Entity ({ent.Index},{ent.Version}) to Enabled",enabledCmdView.ToString());

            var disabledCommand = commands[1];
            Assert.AreEqual(ECBCommand.SetEntityEnabled, disabledCommand.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, disabledCommand.SortKey);

            var disabledEntityCmdView = disabledCommand as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, disabledEntityCmdView.Entity);
            Assert.AreEqual(0, disabledEntityCmdView.EntityCount);

            var disabledCmdView = disabledCommand as EntityCommandBuffer.EntityEnabledCommandView;
            Assert.AreEqual(0, disabledCmdView.IsEnabled);
            Assert.AreEqual($"Set Entity ({ent.Index},{ent.Version}) to Disabled",disabledCmdView.ToString());
        }

#if !DOTS_DISABLE_DEBUG_NAMES
        [Test]
        public void EntityCommandBufferDebugView_SetName_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var name = new FixedString64Bytes("Test Name");
            ecb.SetName(ent, name);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.SetName, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var nameCmdView = cmdView as EntityCommandBuffer.EntityNameCommandView;
            Assert.AreEqual(name, nameCmdView.Name);
            Assert.AreEqual("Set EntityName: Test Name",nameCmdView.ToString());
        }
#endif

            [Test]
        public void EntityCommandBufferDebugView_RemoveComponent_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.RemoveComponent<EcsTestData>(ent);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.RemoveComponent, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(0, componentCmdView.ComponentSize);
            Assert.IsNull(componentCmdView.ComponentValue);
            Assert.AreEqual("Remove EcsTestData Component",componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_RemoveComponentType_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.RemoveComponent(ent, ComponentType.ReadWrite<EcsTestData>());
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.RemoveComponent, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var componentCmdView = cmdView as EntityCommandBuffer.EntityComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), componentCmdView.ComponentTypeIndex);
            Assert.AreEqual(0, componentCmdView.ComponentSize);
            Assert.IsNull(componentCmdView.ComponentValue);
            Assert.AreEqual("Remove EcsTestData Component",componentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_RemoveComponentTypes_ContainsExpectedData()
        {
            var componentTypes = new ComponentTypeSet(typeof(EcsTestData),
                typeof(EcsTestData2), typeof(EcsTestData3));
            var ent = m_Manager.CreateEntity();
            m_Manager.AddComponent(ent, componentTypes);
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.RemoveComponent(ent, componentTypes);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.RemoveMultipleComponents, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var multiComponentCmdView = cmdView as EntityCommandBuffer.EntityMultipleComponentsCommandView;
            Assert.AreEqual(componentTypes.Length, multiComponentCmdView.TypeSet.Length);
            for (int i = 0; i < componentTypes.Length; ++i)
            {
                Assert.AreEqual(componentTypes.GetTypeIndex(i), multiComponentCmdView.TypeSet.GetTypeIndex(i));
            }
            Assert.AreEqual("Remove 3 Components",multiComponentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddComponentForEntityQuery_CaptureAtRecord_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
#pragma warning disable 0618 // EntityQueryCaptureMode.AtRecord is obsolete.
            ecb.AddComponent<EcsTestData2>(query, EntityQueryCaptureMode.AtRecord);
#pragma warning restore 0618
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddComponentForMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesCommandView;
            Assert.AreEqual(ecb.m_Data->m_Allocator.Handle, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());

            var multiEntityComponentCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData2>(), multiEntityComponentCmdView.ComponentTypeIndex);
            Assert.AreEqual(0, multiEntityComponentCmdView.ComponentSize);
            Assertions.Assert.IsNull(multiEntityComponentCmdView.ComponentValue);
            Assert.AreEqual("Add EcsTestData2 Component to 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddComponentTypeForEntityQuery_CaptureAtRecord_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
#pragma warning disable 0618 // EntityQueryCaptureMode.AtRecord is obsolete.
            ecb.AddComponent(query, ComponentType.ReadWrite<EcsTestData2>(), EntityQueryCaptureMode.AtRecord);
#pragma warning restore 0618
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddComponentForMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesCommandView;
            Assert.AreEqual(ecb.m_Data->m_Allocator, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());

            var multiEntityComponentCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData2>(), multiEntityComponentCmdView.ComponentTypeIndex);
            Assert.AreEqual(0, multiEntityComponentCmdView.ComponentSize);
            Assertions.Assert.IsNull(multiEntityComponentCmdView.ComponentValue);
            Assert.AreEqual("Add EcsTestData2 Component to 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddComponentForEntityQueryWithValue_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            ecb.AddComponent(query, new EcsTestData2 { value0 = 17, value1 = 23 });
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddComponentForMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesComponentCommandView;
            Assert.AreEqual(ecb.m_Data->m_Allocator, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());

            var multiEntityComponentCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData2>(), multiEntityComponentCmdView.ComponentTypeIndex);
            Assert.AreEqual(sizeof(EcsTestData2), multiEntityComponentCmdView.ComponentSize);
            var actualValue = (EcsTestData2)multiEntityComponentCmdView.ComponentValue;
            Assert.AreEqual(17, actualValue.value0);
            Assert.AreEqual(23, actualValue.value1);
            Assert.AreEqual("Add EcsTestData2 Component to 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddComponentTypesForEntityQuery_CaptureAtRecord_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            var componentTypes = new ComponentTypeSet(typeof(EcsTestData2),
                typeof(EcsTestData3), typeof(EcsTestData4));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
#pragma warning disable 0618 // EntityQueryCaptureMode.AtRecord is obsolete.
            ecb.AddComponent(query, componentTypes, EntityQueryCaptureMode.AtRecord);
#pragma warning restore 0618
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddMultipleComponentsForMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesCommandView;
            Assert.AreEqual(ecb.m_Data->m_Allocator, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());

            var multiEntityAndComponentsCmdView =
                cmdView as EntityCommandBuffer.MultipleEntitiesAndComponentsCommandView;
            Assert.AreEqual(componentTypes.Length, multiEntityAndComponentsCmdView.TypeSet.Length);
            for (int i = 0; i < componentTypes.Length; ++i)
            {
                Assert.AreEqual(componentTypes.GetTypeIndex(i), multiEntityAndComponentsCmdView.TypeSet.GetTypeIndex(i));
            }

            Assert.AreEqual("Add 3 Components to 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddSharedComponentForEntityQuery_CaptureAtRecord_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
#pragma warning disable 0618 // EntityQueryCaptureMode.AtRecord is obsolete.
            ecb.AddSharedComponent(query, new EcsTestSharedComp { value = 17 }, EntityQueryCaptureMode.AtRecord);
#pragma warning restore 0618
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddUnmanagedSharedComponentValueForMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesComponentCommandView_WithUnmanagedSharedValue;
            Assert.AreEqual(ecb.m_Data->m_Allocator, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());

            var multiEntityComponentObjectCmdView =
                cmdView as EntityCommandBuffer.MultipleEntitiesComponentCommandView_WithUnmanagedSharedValue;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestSharedComp>(),
                multiEntityComponentObjectCmdView.ComponentTypeIndex);
            //Assert.AreEqual(760342523, multiEntityComponentObjectCmdView.HashCode); // hash value not consistent
            var actualValue = (EcsTestSharedComp)multiEntityComponentObjectCmdView.ComponentValue;
            Assert.AreEqual(17, actualValue.value);

            Assert.AreEqual("Add EcsTestSharedComp Unmanaged Shared Component to 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_SetSharedComponentForEntityQuery_CaptureAtRecord_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
#pragma warning disable 0618 // EntityQueryCaptureMode.AtRecord is obsolete.
            ecb.SetSharedComponent(query, new EcsTestSharedComp { value = 17 }, EntityQueryCaptureMode.AtRecord);
#pragma warning restore 0618
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.SetUnmanagedSharedComponentValueForMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesCommandView;
            Assert.AreEqual(ecb.m_Data->m_Allocator, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());

            var multiEntityComponentObjectCmdView =
                cmdView as EntityCommandBuffer.MultipleEntitiesComponentCommandView_WithUnmanagedSharedValue;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestSharedComp>(),
                multiEntityComponentObjectCmdView.ComponentTypeIndex);
            //Assert.AreEqual(760342523, multiEntityComponentObjectCmdView.HashCode); // hash value not consistent
            var actualValue = (EcsTestSharedComp) multiEntityComponentObjectCmdView.ComponentValue;
            Assert.AreEqual(17, actualValue.value);
            Assert.AreEqual("Set EcsTestSharedComp Unmanaged Shared Component from 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_RemoveComponentTypeForEntityQuery_CaptureAtRecord_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
#pragma warning disable 0618 // EntityQueryCaptureMode.AtRecord is obsolete.
            ecb.RemoveComponent(query, ComponentType.ReadWrite<EcsTestData>(), EntityQueryCaptureMode.AtRecord);
#pragma warning restore 0618
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.RemoveComponentForMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesCommandView;
            Assert.AreEqual(ecb.m_Data->m_Allocator, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());

            var multiEntityComponentCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), multiEntityComponentCmdView.ComponentTypeIndex);
            Assert.AreEqual(0, multiEntityComponentCmdView.ComponentSize);
            Assertions.Assert.IsNull(multiEntityComponentCmdView.ComponentValue);
            Assert.AreEqual("Remove EcsTestData Component from 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_RemoveComponentForEntityQuery_CaptureAtRecord_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
#pragma warning disable 0618 // EntityQueryCaptureMode.AtRecord is obsolete.
            ecb.RemoveComponent<EcsTestData>(query, EntityQueryCaptureMode.AtRecord);
#pragma warning restore 0618
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.RemoveComponentForMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesCommandView;
            Assert.AreEqual(ecb.m_Data->m_Allocator, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());

            var multiEntityComponentCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestData>(), multiEntityComponentCmdView.ComponentTypeIndex);
            Assert.AreEqual(0, multiEntityComponentCmdView.ComponentSize);
            Assertions.Assert.IsNull(multiEntityComponentCmdView.ComponentValue);
            Assert.AreEqual("Remove EcsTestData Component from 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_RemoveComponentTypesForEntityQuery_CaptureAtRecord_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData),
                typeof(EcsTestData2), typeof(EcsTestData3), typeof(EcsTestData4));
            var componentTypes = new ComponentTypeSet(typeof(EcsTestData2),
                typeof(EcsTestData3), typeof(EcsTestData4));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
#pragma warning disable 0618 // EntityQueryCaptureMode.AtRecord is obsolete.
            ecb.RemoveComponent(query, componentTypes, EntityQueryCaptureMode.AtRecord);
#pragma warning restore 0618
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.RemoveMultipleComponentsForMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesCommandView;
            Assert.AreEqual(ecb.m_Data->m_Allocator, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());

            var multiEntityAndComponentsCmdView =
                cmdView as EntityCommandBuffer.MultipleEntitiesAndComponentsCommandView;
            Assert.AreEqual(componentTypes.Length, multiEntityAndComponentsCmdView.TypeSet.Length);
            for (int i = 0; i < componentTypes.Length; ++i)
            {
                Assert.AreEqual(componentTypes.GetTypeIndex(i), multiEntityAndComponentsCmdView.TypeSet.GetTypeIndex(i));
            }

            Assert.AreEqual("Remove 3 Components from 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_DestroyEntitiesForEntityQuery_ContainsExpectedData()
        {
            var archetype = m_Manager.CreateArchetype(typeof(EcsTestData));
            int entityCount = 10;
            using var entities = m_Manager.CreateEntity(archetype, entityCount, World.UpdateAllocator.Handle);

            using var query = m_Manager.CreateEntityQuery(typeof(EcsTestData));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
#pragma warning disable 0618 // EntityQueryCaptureMode.AtRecord is obsolete.
            ecb.DestroyEntity(query, EntityQueryCaptureMode.AtRecord);
#pragma warning restore 0618
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.DestroyMultipleEntities, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var multiEntityCmdView = cmdView as EntityCommandBuffer.MultipleEntitiesCommandView;
            Assert.AreEqual(ecb.m_Data->m_Allocator, multiEntityCmdView.Allocator);
            Assert.AreEqual(entityCount, multiEntityCmdView.EntitiesCount);
            var actualEntities =
                NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<Entity>(multiEntityCmdView.Entities.Ptr,
                    entityCount, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref actualEntities,
                AtomicSafetyHandle.GetTempMemoryHandle());
#endif
            CollectionAssert.AreEquivalent(entities.ToArray(), actualEntities.ToArray());
            Assert.AreEqual("Destroy 10 Entities",multiEntityCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_AddSharedComponent_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity();
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var value = new EcsTestSharedComp { value = 17 };
            ecb.AddSharedComponent(ent, value);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.AddUnmanagedSharedComponentData, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var sharedComponentCmdView = cmdView as EntityCommandBuffer.EntityUnmanagedSharedComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestSharedComp>(), sharedComponentCmdView.ComponentTypeIndex);
            //Assert.AreEqual(760342523, sharedComponentCmdView.HashCode); // hash value not consistent
            var actualValue = (EcsTestSharedComp) sharedComponentCmdView.ComponentValue;
            Assert.AreEqual(17, actualValue.value);
            Assert.AreEqual("Add EcsTestSharedComp UnmanagedSharedComponentData",sharedComponentCmdView.ToString());
        }

        [Test]
        public void EntityCommandBufferDebugView_SetSharedComponent_ContainsExpectedData()
        {
            var ent = m_Manager.CreateEntity(typeof(EcsTestSharedComp));
            using var ecb = new EntityCommandBuffer(World.UpdateAllocator.Handle);
            var value = new EcsTestSharedComp { value = 17 };
            ecb.SetSharedComponent(ent, value);
            var ecbView = new EntityCommandBuffer.EntityCommandBufferDebugView(ecb);

            var commands = ecbView.Commands;
            Assert.AreEqual(1, commands.Length);

            var cmdView = commands[0];
            Assert.AreEqual(ECBCommand.SetUnmanagedSharedComponentData, cmdView.CommandType);
            Assert.AreEqual(ecb.MainThreadSortKey, cmdView.SortKey);

            var entityCmdView = cmdView as EntityCommandBuffer.EntityCommandView;
            Assert.AreEqual(ent, entityCmdView.Entity);
            Assert.AreEqual(0, entityCmdView.EntityCount);

            var sharedComponentCmdView = cmdView as EntityCommandBuffer.EntityUnmanagedSharedComponentCommandView;//EntitySharedComponentCommandView;
            Assert.AreEqual(TypeManager.GetTypeIndex<EcsTestSharedComp>(), sharedComponentCmdView.ComponentTypeIndex);
            //Assert.AreEqual(760342523, sharedComponentCmdView.HashCode); // hash value not consistent
            var actualValue = (EcsTestSharedComp)sharedComponentCmdView.ComponentValue;
            Assert.AreEqual(17, actualValue.value);
            Assert.AreEqual("Set EcsTestSharedComp UnmanagedSharedComponentData",sharedComponentCmdView.ToString());
        }
    }
}
