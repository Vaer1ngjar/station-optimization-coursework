using System;
using System.Collections.Generic;
using MyTestDip.AI.Behaviors;
using MyTestDip.Level;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace MyTestDip.Tests.PlayMode.Behaviors
{
    public class GuardRouteTests
    {
        private readonly Vector3 origin = new Vector3(400f, 100f, 400f);
        private GameObject root;
        private NavMeshData data;
        private NavMeshDataInstance instance;
        private NavMeshAgent agent;
        private NavMeshPath path;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("GuardRouteTests");
            root.transform.position = origin;
            // Г-образный коридор и отдельный остров без соединения с ним.
            var floors = new List<NavMeshBuildSource>
            {
                Floor(4, 0, 12, 4), Floor(8, 4, 4, 12), Floor(18, 8, 4, 4)
            };
            data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), floors,
                new Bounds(new Vector3(9, 0, 4), new Vector3(30, 8, 18)), Vector3.zero, Quaternion.identity);
            Assert.IsNotNull(data);
            instance = NavMesh.AddNavMeshData(data, origin, Quaternion.identity);
            agent = Child("Guard", Vector3.zero).AddComponent<NavMeshAgent>();
            Assert.IsTrue(agent.Warp(origin));
            path = new NavMeshPath();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            if (instance.valid) instance.Remove();
            if (data != null) Object.DestroyImmediate(data);
        }

        [Test]
        public void SamplesEndpointAndFollowsCornersAroundWall()
        {
            Box("Wall", new Vector3(4, 1, 4), new Vector3(1, 2, 1));
            Vector3 target = new Vector3(8, 0, 8);
            Assert.IsTrue(Build(target + Vector3.up));
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);
            Assert.Greater(path.corners.Length, 2);
            Assert.Less(Vector3.Distance(path.corners[path.corners.Length - 1], origin + target), 0.4f);
        }

        [TestCase(RoomId.Vault)]
        [TestCase(RoomId.Med_Vault)]
        [TestCase(RoomId.Med_Transit)]
        public void ChecksRoomBetweenCornersEvenWhenGoalIsOutside(RoomId id)
        {
            BoxCollider box = Box("Room", new Vector3(8, 1, 5), new Vector3(5, 2, 0.1f));
            box.isTrigger = true;
            var zone = box.gameObject.AddComponent<RoomZone>();
            JsonUtility.FromJsonOverwrite("{\"room\":" + (int)id + "}", zone);
            Assert.AreEqual(id == RoomId.Med_Transit, Build(new Vector3(8, 0, 8)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DoorUsesGuardPermissionEvenAfterPlayerOpensIt(bool allowsGuards)
        {
            GameObject gate = Child("Gate", new Vector3(4, 0, 0));
            gate.SetActive(false);
            BoxCollider trigger = gate.AddComponent<BoxCollider>();
            trigger.center = Vector3.up;
            trigger.size = new Vector3(3, 2, 4);
            var door = gate.AddComponent<Door>();
            var leaf = new GameObject("Leaf");
            leaf.transform.SetParent(gate.transform, false);
            BoxCollider slab = leaf.AddComponent<BoxCollider>();
            slab.center = Vector3.up;
            slab.size = new Vector3(0.12f, 2, 4);
            var config = new DoorFixture { leaf = leaf.transform, openForGuards = allowsGuards };
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(config), door);
            gate.SetActive(true);

            Assert.IsTrue(door.RequiresKey);
            Assert.IsTrue(Build(new Vector3(3, 0, 0)), "Можно подойти к двери со своей стороны");
            Assert.AreEqual(allowsGuards, Build(new Vector3(8, 0, 8)));
            door.Unlock();
            leaf.transform.localPosition += Vector3.up * 4;
            Assert.AreEqual(allowsGuards, Build(new Vector3(8, 0, 8)));
        }

        [Test]
        public void RejectsPartialPathMissingSampleAndDisabledAgentAfterSuccess()
        {
            Assert.IsTrue(Build(new Vector3(8, 0, 8)));
            Assert.IsFalse(Build(new Vector3(18, 0, 8)));
            Assert.IsEmpty(path.corners);
            Assert.IsFalse(Build(new Vector3(30, 0, 0)));
            agent.enabled = false;
            Assert.IsFalse(Build(Vector3.zero));
        }

        [Test]
        public void SolidWallAcrossLaterSegmentBlocksEvenWithWalkableMesh()
        {
            Box("Wall", new Vector3(8, 1, 5), new Vector3(5, 2, 0.1f));
            Assert.IsFalse(Build(new Vector3(8, 0, 8)));
            Assert.IsEmpty(path.corners);
        }

        [Test]
        public void SamplingOffEdgeCannotPullGoalBackThroughWall()
        {
            Vector3 offEdge = new Vector3(4, 0, 2.4f);
            Assert.IsTrue(Build(offEdge));
            Box("Wall", new Vector3(4, 1, 2), new Vector3(2, 2, 0.1f));
            Assert.IsFalse(Build(offEdge));
        }

        private bool Build(Vector3 target)
        {
            Physics.SyncTransforms();
            return GuardRoute.TryBuild(agent, origin + target, 1.5f, path);
        }

        private GameObject Child(string name, Vector3 position)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(root.transform, false);
            obj.transform.localPosition = position;
            return obj;
        }

        private BoxCollider Box(string name, Vector3 position, Vector3 size)
        {
            BoxCollider box = Child(name, position).AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        private static NavMeshBuildSource Floor(float x, float z, float width, float depth)
        {
            return new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(width, 1, depth),
                transform = Matrix4x4.Translate(new Vector3(x, -0.5f, z))
            };
        }

        [Serializable]
        private class DoorFixture
        {
            public Transform leaf;
            public bool openForGuards;
            public bool requiresKey = true;
        }
    }
}
