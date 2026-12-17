using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace Naghsh.Content
{
    [Serializable]
    public sealed class AuthoredEntity
    {
        public string id;
        public string assetId;
        public GameObject prefab;
        public Vector2 position;
        public bool initiallyVisible = true;
        public float rotation;
        public Vector2 size = new Vector2(110, 110);
        public string category = "";
        public string initialLogicalState = "";
        public bool initiallyLocked;
        public bool initiallyInteractionEnabled = true;
        public string initialSnapTargetId;
        public AuthoredInteractions interactions = new AuthoredInteractions();
        public AuthoredPhysicsBody physics = new AuthoredPhysicsBody();
    }
    [Serializable]
    public sealed class AuthoredSymbol { public string id; public string displayText; }
    [Serializable]
    public sealed class AuthoredHint { public string id; public string text; }

    [CreateAssetMenu(menuName = "Naghsh/Level Definition", fileName = "Level")]
    public sealed class LevelAsset : ScriptableObject
    {
        [SerializeField] private string levelId;
        [SerializeField] private int schemaVersion = 1;
        [SerializeField] private int contentRevision = 1;
        [SerializeField] private string displayName;
        [SerializeField] private List<AuthoredEntity> entities = new List<AuthoredEntity>();
        [SerializeField] private List<AuthoredSymbol> symbols = new List<AuthoredSymbol>();
        [SerializeField] private List<string> answerSymbolIds = new List<string>();
        [SerializeField] private bool requireAnswerReveal;
        public bool RequireAnswerReveal => requireAnswerReveal;
        [SerializeField] private bool answerOrdered = true;
        [SerializeField] private List<AuthoredHint> hints = new List<AuthoredHint>();
        [SerializeField] private List<string> hintIds = new List<string>();
        [SerializeField] private List<string> ruleIds = new List<string>();
        [SerializeField] private List<AuthoredSnapTarget> snapTargets = new List<AuthoredSnapTarget>();
        [SerializeField] private List<AuthoredVariable> variables = new List<AuthoredVariable>();
        [SerializeField] private List<AuthoredRule> rules = new List<AuthoredRule>();
        [SerializeField] private List<AuthoredSequence> sequences = new List<AuthoredSequence>();
        [SerializeField] private List<string> timerIds = new List<string>();
        [SerializeField] private int maximumRuleExecutionsPerCycle = 128;
        [SerializeField] private int maximumQueuedEvents = 1024;
        [SerializeField] private List<PhysicalMaterialAsset> physicalMaterials = new List<PhysicalMaterialAsset>();
        [SerializeField] private List<AuthoredForceField> forceFields=new List<AuthoredForceField>();
        [SerializeField] private float maximumEnvironmentalForce=100;
        [SerializeField] private AuthoredLiquids liquids=new AuthoredLiquids();
        [SerializeField] private AuthoredOptics optics=new AuthoredOptics();
        [SerializeField] private AuthoredPhysicsWorld physicsWorld = new AuthoredPhysicsWorld();
        public LevelDefinition CreateDefinition()
        {
            var definition = new LevelDefinition(levelId, schemaVersion, contentRevision, displayName,
                entities.Select(e => e == null ? null : new EntityDefinition(e.id, e.assetId, e.position.x, e.position.y, e.initiallyVisible,
                    e.rotation, e.size.x, e.size.y, e.category, e.initialLogicalState, e.initiallyLocked, e.initialSnapTargetId, e.interactions?.Snapshot(),e.initiallyInteractionEnabled,e.physics?.Snapshot())),
                symbols.Select(s => s == null ? null : new SymbolDefinition(s.id, s.displayText)),
                new AnswerDefinition(answerSymbolIds, answerOrdered), hintIds, ruleIds,
                snapTargets.Select(t => t?.Snapshot()),variables.Select(v => v?.Snapshot()),rules.Select(r => r?.Snapshot()),
                sequences.Select(s => s?.Snapshot()),timerIds,new RuleLimits(maximumRuleExecutionsPerCycle,maximumQueuedEvents),physicalMaterials.Select(m=>m==null?null:m.Snapshot()),physicsWorld?.Snapshot(),(forceFields??new List<AuthoredForceField>()).Select(f=>f?.Snapshot()),maximumEnvironmentalForce,optics?.Snapshot(),liquids?.Snapshot(),
                hints.Select(h => h == null ? null : new HintDefinition(h.id, h.text)));
            var errors = new List<string>(LevelValidator.Validate(definition));
            var assets = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            foreach (var entity in entities)
            {
                if (entity == null) continue;
                if (entity.prefab == null) errors.Add($"Entity '{entity.id}' is missing its prefab.");
                else if (entity.prefab.GetComponent<RectTransform>() == null || entity.prefab.GetComponent<Graphic>() == null)
                    errors.Add($"Entity '{entity.id}' requires a UI prefab with RectTransform and Graphic.");
                if (string.IsNullOrWhiteSpace(entity.assetId)) continue;
                if (assets.TryGetValue(entity.assetId, out var prefab) && prefab != entity.prefab)
                    errors.Add($"Asset identifier '{entity.assetId}' maps to different prefabs.");
                assets[entity.assetId] = entity.prefab;
            }
            if (errors.Count > 0) throw new ArgumentException($"Level asset '{name}':\n" + string.Join("\n", errors));
            return definition;
        }
        // Copy the binding table when loading; presentation does not read mutable authored lists during play.
        public IReadOnlyDictionary<string, GameObject> CreateBindings()
        {
            CreateDefinition();
            return entities.GroupBy(e => e.assetId).ToDictionary(g => g.Key, g => g.First().prefab, StringComparer.Ordinal);
        }
    }
}
