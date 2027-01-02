using System;
using System.Collections.Generic;
using UnityEngine;

namespace CorporateMeltdown.Core
{
    public enum PlanMarkerKind { Exit, Item, Target, Watch }

    [Serializable]
    public class PlanRoom
    {
        public string name;
        [Tooltip("Room centre in world coordinates (x, z).")] public Vector2 center;
        public Vector2 size;
        public Color color = new Color(0.5f, 0.55f, 0.65f, 0.6f);
    }

    [Serializable]
    public class PlanMarker
    {
        public PlanMarkerKind kind;
        public string label;
        [TextArea] public string note;
        [Tooltip("Position in world coordinates (x, z).")] public Vector2 position;
    }

    [Serializable]
    public class PlanRoute
    {
        public string label;
        public Color color = Color.white;
        public bool closed;
        public List<Vector2> points = new List<Vector2>();
    }

    /// <summary>
    /// Office plan of a company for the board in the apartment: rooms, exit, items, prank targets and guard
    /// routes.
    /// </summary>
    [CreateAssetMenu(menuName = "CorporateMeltdown/Office Plan", fileName = "Plan")]
    public class OfficePlan : ScriptableObject
    {
        public Vector2 boundsMin;
        public Vector2 boundsMax;
        public List<PlanRoom> rooms = new List<PlanRoom>();
        public List<PlanMarker> markers = new List<PlanMarker>();
        public List<PlanRoute> routes = new List<PlanRoute>();
    }
}
