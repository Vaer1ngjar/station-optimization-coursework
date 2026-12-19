using System;
using System.Collections.Generic;
using MyTestDip.Level;
using UnityEngine;

namespace MyTestDip.UI
{
    internal readonly struct StationMapPassage
    {
        public readonly Vector2 Center;
        public readonly float Width;
        public readonly bool AlongX;
        public readonly bool RequiresAccess;
        public readonly bool IsJunction;

        private StationMapPassage(Vector2 center, float width, bool alongX, bool requiresAccess, bool isJunction = false)
        {
            Center = center;
            Width = width;
            AlongX = alongX;
            RequiresAccess = requiresAccess;
            IsJunction = isJunction;
        }

        public static List<StationMapPassage> FindIn(GameObject[] roots, Func<Vector3, Vector2> project, float scale)
        {
            var doors = new List<Door>();
            Transform frames = null;
            foreach (GameObject root in roots)
            {
                if (root.name == "Environment")
                    frames = root.transform.Find("KitSolid/DoorFrames");
                doors.AddRange(root.GetComponentsInChildren<Door>());
            }

            var passages = new List<StationMapPassage>();
            if (frames != null)
            {
                foreach (Transform frame in frames)
                {
                    Vector2 center = project(frame.position);
                    bool alongX = Mathf.Abs(frame.right.x) > Mathf.Abs(frame.right.z);
                    bool locked = doors.Exists(door =>
                    {
                        Vector3 offset = door.transform.position - frame.position;
                        offset.y = 0f;
                        return door.RequiresKey && offset.sqrMagnitude < 0.04f;
                    });
                    passages.Add(new StationMapPassage(center, 2f * scale, alongX, locked));
                }
            }

            // Стыки открытых коридоров из map3, без дверной рамы.
            foreach (Vector3 junction in new[]
            {
                new Vector3(4f, 0f, 16f),
                new Vector3(28f, 0f, 24f), new Vector3(60f, 0f, 24f),
                new Vector3(28f, 0f, 40f), new Vector3(60f, 0f, 40f)
            })
            {
                passages.Add(new StationMapPassage(project(junction), 8f * scale, true, false, isJunction: true));
            }

            // На горизонтальной стене проёмы идут по X, на вертикальной — по Y.
            passages.Sort((a, b) => a.Center.x != b.Center.x
                ? a.Center.x.CompareTo(b.Center.x)
                : a.Center.y.CompareTo(b.Center.y));
            return passages;
        }
    }
}
