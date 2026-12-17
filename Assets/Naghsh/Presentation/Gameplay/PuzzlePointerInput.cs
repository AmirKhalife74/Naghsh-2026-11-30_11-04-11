using System.Collections.Generic;
using Naghsh.Engine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;

namespace Naghsh.Presentation
{
    // InputSystemUIInputModule owns device input and EventSystem capture; this adapter owns gameplay eligibility.
    public sealed class PuzzlePointerInput : MonoBehaviour, IPointerDownHandler, IPointerMoveHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, ICancelHandler
    {
        private GameplayController controller;
        private RectTransform coordinates;
        private InputDevice capturedDevice;
        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        public void Initialize(GameplayController owner, RectTransform container) { controller = owner; coordinates = container; }
        private InteractionSystem Interactions => controller?.Session?.Interactions;
        private void OnEnable() => InputSystem.onDeviceChange += OnDeviceChange;
        private void OnDisable() { InputSystem.onDeviceChange -= OnDeviceChange; Cancel("Input disabled"); }
        public bool ScreenToPuzzle(Vector2 screen, Camera camera, out Vector2 local) => RectTransformUtility.ScreenPointToLocalPointInRectangle(coordinates, screen, camera, out local);
        public EntityView ResolveTopEntity(PointerEventData data)
        {
            if (controller?.Session?.State == null || !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, data.position, data.pressEventCamera)) return null;
            hits.Clear(); EventSystem.current.RaycastAll(data, hits);
            foreach (var hit in hits)
            {
                var view = hit.gameObject.GetComponentInParent<EntityView>();
                // A HUD or unrelated graphic is a barrier; stale ineligible entity graphics can be skipped.
                if (view == null || !view.transform.IsChildOf(coordinates)) return null;
                if (view.IsInteractive && controller.Session.State.Entities.TryGetValue(view.EntityId, out var state) && state.Visible && !state.Locked && state.InteractionEnabled) return view;
            }
            return null;
        }
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || Interactions == null) return;
            var view = ResolveTopEntity(data);
            if (view != null && Sample(data, out var sample) && Interactions.PointerDown(view.EntityId, sample))
            {
                capturedDevice = (data as ExtendedPointerEventData)?.device;
                EventSystem.current.SetSelectedGameObject(gameObject, data);
            }
        }
        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;
        public void OnBeginDrag(PointerEventData data) => OnDrag(data);
        public void OnPointerMove(PointerEventData data) => OnDrag(data);
        public void OnDrag(PointerEventData data)
        { if (Interactions != null && Sample(data, out var sample)) Interactions.PointerMove(sample); }
        public void OnPointerUp(PointerEventData data)
        {
            if (Interactions?.ActivePointerId != data.pointerId) return;
            var control = (data as ExtendedPointerEventData)?.control;
            for (; control != null; control = control.parent)
                if (control is TouchControl touch && touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                { Cancel("Touch cancelled"); return; }
            if (Sample(data, out var sample)) Interactions.PointerUp(sample); else Cancel("Coordinate conversion failed");
            capturedDevice = null;
        }
        public void OnEndDrag(PointerEventData data) { /* PointerUp commits. EndDrag must never submit a second release. */ }
        public void OnCancel(BaseEventData data) => Cancel("UI cancelled");
        internal void ForgetDeviceCapture() => capturedDevice = null;
        public void Cancel(string reason) { Interactions?.Cancel(reason); capturedDevice = null; }
        private void OnApplicationPause(bool paused) { if (paused) Cancel("Application paused"); }
        private void OnApplicationFocus(bool focused) { if (!focused) Cancel("Focus lost"); }
        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device == capturedDevice && (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected || change == InputDeviceChange.Disabled)) Cancel("Pointer device unavailable");
        }
        private bool Sample(PointerEventData data, out PointerSample sample)
        {
            sample = default;
            if (coordinates == null || !ScreenToPuzzle(data.position, data.pressEventCamera, out var local)) return false;
            sample = new PointerSample(data.pointerId, local.x, local.y, Time.unscaledTimeAsDouble); return true;
        }
    }
}
