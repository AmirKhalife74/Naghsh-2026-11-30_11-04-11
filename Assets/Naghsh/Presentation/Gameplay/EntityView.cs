using Naghsh.Engine;
using UnityEngine;
using UnityEngine.UI;
namespace Naghsh.Presentation
{
    [RequireComponent(typeof(RectTransform), typeof(Graphic))]
    public sealed class EntityView : MonoBehaviour
    {
        public string EntityId { get; private set; }
        public bool IsInteractive => definition?.Interactions.IsInteractive == true;
        public bool DragFeedback => definition?.Interactions.Drag?.VisualFeedback == true;
        // Production art is authored, so selection/toggle feedback becomes a restrained tint and a
        // single gold outline instead of the saturated development colours.
        public bool ProductionStyle { get; set; }
        private EntityDefinition definition;
        private Graphic graphic;
        private Color originalColor;
        private Outline outline;
        private float feedbackUntil;
        public void RequestFeedback() => feedbackUntil = Time.unscaledTime + .3f;
        public void Bind(EntityDefinition value)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f); rect.localScale = Vector3.one;
            definition = value; EntityId = value.Id; graphic = GetComponent<Graphic>(); originalColor = graphic.color;
            outline = gameObject.GetComponent<Outline>() ?? gameObject.AddComponent<Outline>();
            foreach (var child in GetComponentsInChildren<Graphic>()) child.raycastTarget = false;
            var label = GetComponentInChildren<Text>(); if (label != null) label.text = value.Id + "  >";
        }
        public void Apply(EntityState state, bool selected, bool dragging, PhysicsSnapshot? presentationPose = null)
        {
            var rect = (RectTransform)transform;
            var pose=presentationPose ?? new PhysicsSnapshot(state.X,state.Y,state.Rotation);
            var position=new Vector2(pose.X,pose.Y);var rotation=Quaternion.Euler(0,0,pose.Angle);
            if(rect.anchoredPosition!=position)rect.anchoredPosition=position;if(rect.localRotation!=rotation)rect.localRotation=rotation;
            rect.sizeDelta = new Vector2(definition.Width, definition.Height);
            gameObject.SetActive(state.Visible); graphic.raycastTarget = definition.Interactions.IsInteractive && !state.Locked && state.Visible && state.InteractionEnabled;
            var tint = originalColor;
            if (definition.Interactions.Toggle != null)
            {
                var index = definition.Interactions.Toggle.States.IndexOf(state.LogicalState);
                var ratio = index / (float)(definition.Interactions.Toggle.States.Count - 1);
                tint = ProductionStyle
                    ? Color.Lerp(Color.Lerp(originalColor, Color.black, .34f), originalColor, ratio)
                    : Color.Lerp(originalColor, new Color(.85f,.35f,.65f), ratio);
            }
            graphic.color = Time.unscaledTime < feedbackUntil ? Color.Lerp(tint,Color.white,.65f) : tint;
            outline.enabled = ProductionStyle ? state.Locked || !string.IsNullOrEmpty(state.SnapTargetId)
                : selected || state.Locked || !string.IsNullOrEmpty(state.SnapTargetId);
            outline.effectDistance = ProductionStyle ? new Vector2(2,-2) : new Vector2(4, -4);
            outline.effectColor = ProductionStyle
                ? (state.Locked ? new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, .9f)
                                : new Color(.78f,.62f,.35f,.55f))
                : (state.Locked ? new Color(.05f,.3f,.12f) : !string.IsNullOrEmpty(state.SnapTargetId) ? Color.green : dragging ? Color.cyan : Color.yellow);
        }
    }
}
