using System;
using System.Collections.Generic;
using Naghsh.Engine;
using UnityEngine;
namespace Naghsh.Content
{
    [Serializable]
    public sealed class AuthoredInteractions
    {
        public bool tappable;
        public float tapMovementThreshold = 12;
        public float tapDurationThreshold = .4f;
        public AuthoredDrag drag = new AuthoredDrag();
        public AuthoredRotation rotation = new AuthoredRotation();
        public bool snappable;
        public List<string> snapTargetIds = new List<string>();
        public bool toggleable;
        public bool toggleOnTap = true;
        public List<string> states = new List<string>();
        public bool detectOverlap;
        [Range(0, 1)] public float overlapThreshold = .25f;
        public GesturePreference gesturePreference;
        public InteractionDefinition Snapshot() => new InteractionDefinition(
            tappable ? new TapCapability(tapMovementThreshold, tapDurationThreshold) : null,
            drag != null && drag.enabled ? drag.Snapshot() : null,
            rotation != null && rotation.enabled ? rotation.Snapshot() : null,
            snappable ? new SnapCapability(snapTargetIds) : null,
            toggleable ? new ToggleCapability(states, toggleOnTap) : null,
            detectOverlap ? new OverlapCapability(overlapThreshold) : null, gesturePreference);
    }
    [Serializable]
    public sealed class AuthoredDrag
    {
        public bool enabled;
        public MovementAxis axis;
        public bool bounded;
        public Vector2 minimum = new Vector2(-280, -240);
        public Vector2 maximum = new Vector2(280, 240);
        public float startThreshold = 12;
        public bool returnOnInvalidDrop;
        public bool visualFeedback = true;
        public DragCapability Snapshot() => new DragCapability(axis,
            bounded ? new MovementBounds(minimum.x, maximum.x, minimum.y, maximum.y) : null,
            startThreshold, returnOnInvalidDrop, visualFeedback);
    }
    [Serializable]
    public sealed class AuthoredRotation
    {
        public bool enabled;
        public bool onTap;
        public bool continuous = true;
        public float increment = 45;
        public float startThreshold = 12;
        public bool constrained;
        public float minimum;
        public float maximum = 270;
        public float snapIncrement;
        public RotationCapability Snapshot() => new RotationCapability(onTap, continuous, increment, startThreshold, constrained, minimum, maximum, snapIncrement);
    }
    [Serializable]
    public sealed class AuthoredSnapTarget
    {
        public string id;
        public Vector2 position;
        public bool requireRotation;
        public float rotation;
        public float positionTolerance = 35;
        public float rotationTolerance = 12;
        public List<string> entityIds = new List<string>();
        public List<string> categories = new List<string>();
        public bool exclusive = true;
        public bool lockOnSnap;
        public SnapTargetDefinition Snapshot() => new SnapTargetDefinition(id, position.x, position.y, positionTolerance,
            requireRotation ? rotation : (float?)null, rotationTolerance, entityIds, categories, exclusive, lockOnSnap);
    }
}
