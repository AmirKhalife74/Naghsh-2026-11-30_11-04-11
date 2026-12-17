using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using Naghsh.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Naghsh.Editor
{
    // Builds the production chapter: original art, one prefab per interactive asset, the shared
    // symbol/socket libraries, five authored level assets and the scene wiring. Re-runnable and
    // idempotent; it never overwrites existing level assets so hand edits survive.
    public static class ProductionFixtures
    {
        private const string PrefabRoot = "Assets/Naghsh/Content/Prefabs/Chapter/";
        private const string LevelRoot = "Assets/Naghsh/Content/Levels/";
        private const string LibraryRoot = "Assets/Naghsh/Content/Libraries/";

        [MenuItem("Naghsh/Generate Chapter 01 Art")]
        public static void GenerateArt() { ChapterArt.GenerateAll(); AssetDatabase.Refresh(); }

        // Loads every production level and replays its intended solution through the real engine,
        // reporting the exact simulation state. Used to validate the chapter after authoring.
        [MenuItem("Naghsh/Validate Production Chapter")]
        public static void ValidateChapter()
        {
            var paths = new[]
            {
                LevelRoot + "chapter-01-shadow.asset", LevelRoot + "chapter-02-tile.asset", LevelRoot + "chapter-03-wind.asset",
                LevelRoot + "chapter-04-orosi.asset", LevelRoot + "chapter-05-cistern.asset"
            };
            for (var index = 0; index < paths.Length; index++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>(paths[index]);
                if (asset == null) { Debug.Log("NAGHSH validate: missing " + paths[index]); continue; }
                var definition = asset.CreateDefinition();
                var clock = new ManualGameplayClock();
                var session = new GameSession(clock); session.Initialize();
                session.Load(definition); session.Start();
                var notes = new List<string>();
                switch (index)
                {
                    case 0:
                        session.Interactions.MoveEntity("lamp", -260f, 60f);
                        session.ProcessRules();
                        var shadow = session.Optics.Shadows["shadow-fish"];
                        notes.Add("coverage=" + shadow.Coverage.ToString("0.###") + " pattern=" + shadow.PatternMatched
                            + " shadowed=" + string.Join(",", shadow.Shadowed.Select(s => s ? "1" : "0"))
                            + " intensity=" + string.Join(",", shadow.Intensities.Select(i => i.ToString("0.##"))));
                        break;
                    case 1:
                        var targets = new[] { new Vector2(-75, 135), new Vector2(75, 135), new Vector2(-75, -15), new Vector2(75, -15) };
                        for (var i = 0; i < 4; i++)
                        {
                            session.Interactions.RotateEntity("shard-" + i, 0f);
                            session.Interactions.MoveEntity("shard-" + i, targets[i].x, targets[i].y);
                            notes.Add("shard" + i + "=" + session.Interactions.SnapEntity("shard-" + i, "tile-" + i));
                        }
                        break;
                    case 2:
                        session.Interactions.ToggleEntity("fan");
                        session.ProcessRules();
                        notes.Add("field=" + session.Environment.Fields["wind"].Enabled);
                        for (var i = 0; i < 900 && !session.State.Entities["clue"].Visible; i++)
                        {
                            clock.Advance(definition.PhysicsWorld.TimeStep);
                            session.ProcessRules();
                        }
                        notes.Add("leaf0=" + session.State.Entities["leaf-0"].X.ToString("0.#") + "/" + session.State.Entities["leaf-0"].Y.ToString("0.#"));
                        break;
                    case 3:
                        session.Interactions.MoveEntity("amber-pane", -100f, 120f);
                        notes.Add("snapA=" + session.Interactions.SnapEntity("amber-pane", "glass-sun"));
                        session.Interactions.MoveEntity("leaf-pane", 60f, 120f);
                        notes.Add("snapB=" + session.Interactions.SnapEntity("leaf-pane", "glass-leaf"));
                        session.Optics.Evaluate();
                        var receiver = session.Optics.Receivers["rosette-receiver"];
                        notes.Add("lit=" + receiver.Illuminated + " matched=" + receiver.ColorMatched
                            + " rgb=" + receiver.Color.R.ToString("0.##") + "/" + receiver.Color.G.ToString("0.##") + "/" + receiver.Color.B.ToString("0.##")
                            + " intensity=" + receiver.Intensity.ToString("0.###"));
                        foreach (var path in session.Optics.Paths) notes.Add("path " + path.Start.X.ToString("0") + "," + path.Start.Y.ToString("0") + "->" + path.End.X.ToString("0") + "," + path.End.Y.ToString("0"));
                        break;
                    default:
                        session.Interactions.ToggleEntity("valve-handle");
                        session.Interactions.ToggleEntity("spring-tap");
                        for (var i = 0; i < 1500 && !session.State.Entities["clue"].Visible; i++)
                        {
                            session.Liquids.Step(definition.PhysicsWorld.TimeStep);
                            clock.Advance(definition.PhysicsWorld.TimeStep);
                            session.ProcessRules();
                        }
                        notes.Add("tank=" + session.Liquids.Containers["tank"].Volume.ToString("0.##")
                            + " basin=" + session.Liquids.Containers["basin"].Volume.ToString("0.##")
                            + " boat=" + session.State.Entities["boat"].Y.ToString("0.#")
                            + " conservation=" + session.Liquids.ConservationError.ToString("0.######"));
                        break;
                }
                session.ProcessRules();
                Debug.Log("NAGHSH validate " + definition.Id + ": symbols=[" + string.Join(",", session.State.RevealedSymbols)
                    + "] clue=" + session.State.Entities["clue"].Visible + " | " + string.Join(" | ", notes));
                session.Dispose();
            }
        }

        [MenuItem("Naghsh/Create Missing Production Chapter")]
        public static void Create()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ChapterArt.GenerateAll();
            AssetDatabase.Refresh();
            var blank = Blank();
            var libraries = Libraries();
            var materials = OpticalMaterials();
            var prefabs = Prefabs(blank);
            var levels = new[]
            {
                ShadowLevel(prefabs, materials),
                TileLevel(prefabs),
                WindLevel(prefabs, blank),
                WindowLevel(prefabs, materials),
                CisternLevel(prefabs, blank)
            };
            AssetDatabase.SaveAssets();
            // Opening a scene unloads previously loaded assets, so wiring reacquires them by path.
            WireScene(levels.Select(AssetDatabase.GetAssetPath).ToArray(),
                AssetDatabase.GetAssetPath(libraries.Item1), AssetDatabase.GetAssetPath(libraries.Item2));
            Debug.Log("NAGHSH production chapter created: " + levels.Length + " levels.");
        }

        // ---- plumbing -------------------------------------------------------------------------

        private static Sprite Sprite(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ChapterArt.Path(name));
            if (sprite == null) throw new InvalidOperationException("Missing chapter art: " + name);
            return sprite;
        }

        private static GameObject Blank()
        {
            var canvas = new ArtCanvas(4, 4, 1);
            canvas.Fill(new Color(1f, 1f, 1f, 0f));
            canvas.Save(ChapterArt.Path("chapter-blank"));
            AssetDatabase.Refresh();
            return Prefab("blank", Sprite("chapter-blank"), Color.clear);
        }

        private static GameObject Prefab(string name, Sprite sprite, Color tint = default)
        {
            var path = PrefabRoot + "chapter-" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            Directory.CreateDirectory(PrefabRoot);
            var go = new GameObject("chapter-" + name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            image.color = tint == default ? Color.white : tint;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static (SymbolLibraryAsset, SocketLibraryAsset) Libraries()
        {
            Directory.CreateDirectory(LibraryRoot);
            var symbolPath = LibraryRoot + "chapter01-symbols.asset";
            var symbols = AssetDatabase.LoadAssetAtPath<SymbolLibraryAsset>(symbolPath);
            if (symbols == null)
            {
                symbols = ScriptableObject.CreateInstance<SymbolLibraryAsset>();
                var fallback = new[] { "A", "B", "C", "D", "E", "F" };
                var entries = new List<SymbolLibraryAsset.Entry>();
                for (var i = 0; i < ChapterArt.GlyphIds.Length; i++)
                    entries.Add(new SymbolLibraryAsset.Entry { symbolId = ChapterArt.GlyphIds[i], sprite = Sprite(ChapterArt.GlyphIds[i]) });
                var holder = new LibraryWriter { entries = entries, fallback = fallback };
                AssetDatabase.CreateAsset(symbols, symbolPath);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(holder), symbols);
                EditorUtility.SetDirty(symbols);
            }
            var socketPath = LibraryRoot + "chapter01-sockets.asset";
            var sockets = AssetDatabase.LoadAssetAtPath<SocketLibraryAsset>(socketPath);
            if (sockets == null)
            {
                sockets = ScriptableObject.CreateInstance<SocketLibraryAsset>();
                var slot = Sprite("chapter-slot");
                var entries = new List<SocketLibraryAsset.Entry>
                {
                    new SocketLibraryAsset.Entry { targetId = "tile-0", sprite = slot, size = new Vector2(150, 150) },
                    new SocketLibraryAsset.Entry { targetId = "tile-1", sprite = slot, size = new Vector2(150, 150) },
                    new SocketLibraryAsset.Entry { targetId = "tile-2", sprite = slot, size = new Vector2(150, 150) },
                    new SocketLibraryAsset.Entry { targetId = "tile-3", sprite = slot, size = new Vector2(150, 150) },
                    new SocketLibraryAsset.Entry { targetId = "glass-sun", sprite = slot, size = new Vector2(132, 150) },
                    new SocketLibraryAsset.Entry { targetId = "glass-leaf", sprite = slot, size = new Vector2(132, 150) }
                };
                AssetDatabase.CreateAsset(sockets, socketPath);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SocketWriter { entries = entries }), sockets);
                EditorUtility.SetDirty(sockets);
            }
            AssetDatabase.SaveAssets();
            return (symbols, sockets);
        }

        [Serializable] private sealed class LibraryWriter
        { public List<SymbolLibraryAsset.Entry> entries = new List<SymbolLibraryAsset.Entry>(); public string[] fallback; }
        [Serializable] private sealed class SocketWriter
        { public List<SocketLibraryAsset.Entry> entries = new List<SocketLibraryAsset.Entry>(); }

        private static readonly Dictionary<string, string> MaterialPaths = new Dictionary<string, string>();
        private static Dictionary<string, OpticalMaterialAsset> materialCache = new Dictionary<string, OpticalMaterialAsset>();

        private static string MaterialPath(string id)
            => MaterialPaths.TryGetValue(id, out var path) ? path : "Assets/Naghsh/Content/Materials/" + id + ".asset";

        private static Dictionary<string, OpticalMaterialAsset> OpticalMaterials()
        {
            var result = new Dictionary<string, OpticalMaterialAsset>();
            MaterialPaths["opaque-stone"] = "Assets/Naghsh/Content/Materials/optical-opaque-stone.asset";
            MaterialPaths["opaque-wood"] = "Assets/Naghsh/Content/Materials/optical-opaque-wood.asset";
            MaterialPaths["mirror"] = "Assets/Naghsh/Content/Materials/optical-mirror.asset";
            void Add(string id, OpticalMaterialKind kind, Vector3 transmission, bool mirror)
            {
                var path = "Assets/Naghsh/Content/Materials/" + id + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<OpticalMaterialAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<OpticalMaterialAsset>();
                    AssetDatabase.CreateAsset(asset, path);
                    var so = new SerializedObject(asset);
                    so.FindProperty("materialId").stringValue = id;
                    so.FindProperty("kind").enumValueIndex = (int)kind;
                    so.FindProperty("transmission").vector3Value = transmission;
                    so.FindProperty("attenuation").floatValue = 1f;
                    so.FindProperty("reflectivity").floatValue = mirror ? 1f : 1f;
                    so.FindProperty("twoSided").boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(asset);
                }
                result[id] = asset;
            }
            Add("optics-amber-glass", OpticalMaterialKind.Transmissive, new Vector3(1f, 1f, 0.15f), false);
            Add("optics-leaf-glass", OpticalMaterialKind.Transmissive, new Vector3(0.2f, 1f, 0.6f), false);
            Add("optics-rose-glass", OpticalMaterialKind.Transmissive, new Vector3(1f, 0.35f, 0.45f), false);
            Add("optics-indigo-glass", OpticalMaterialKind.Transmissive, new Vector3(0.35f, 0.4f, 1f), false);
            Add("optics-orosi-mirror", OpticalMaterialKind.Mirror, Vector3.one, true);
            result["opaque-stone"] = AssetDatabase.LoadAssetAtPath<OpticalMaterialAsset>(MaterialPath("opaque-stone"));
            result["opaque-wood"] = AssetDatabase.LoadAssetAtPath<OpticalMaterialAsset>(MaterialPath("opaque-wood"));
            AssetDatabase.SaveAssets();
            materialCache = result;
            return result;
        }

        private static Dictionary<string, GameObject> Prefabs(GameObject blank)
        {
            var result = new Dictionary<string, GameObject> { ["blank"] = blank };
            void Add(string name) => result[name] = Prefab(name, Sprite("chapter-" + name));
            foreach (var name in new[] { "room", "lamp", "fish", "glint", "workbench", "tile-part-0", "tile-part-1",
                "tile-part-2", "tile-part-3", "tile-ghost", "courtyard", "inscription", "leaf-0", "leaf-1", "leaf-2",
                "fan", "orosi", "glass-amber", "glass-turquoise", "glass-rose", "glass-indigo", "mirror", "rosette",
                "slot", "cistern", "vessel-large", "vessel-small", "valve", "float" })
                Add(name);
            return result;
        }

        private static AuthoredEntity Entity(Dictionary<string, GameObject> prefabs, string id, string art, float x, float y,
            float width, float height, bool visible = true, float rotation = 0f)
            => new AuthoredEntity
            {
                id = id, assetId = art, prefab = prefabs[art], position = new Vector2(x, y), size = new Vector2(width, height),
                initiallyVisible = visible, rotation = rotation, interactions = new AuthoredInteractions()
            };

        private static AuthoredAction Action(ActionKind kind, string entity = null, string reference = null, string text = null)
            => new AuthoredAction { kind = kind, entityId = entity, referenceId = reference, text = text };

        private static AuthoredConditionNode All(params AuthoredConditionNode[] children)
        {
            var root = new AuthoredConditionNode { kind = ConditionKind.All };
            for (var i = 0; i < children.Length; i++) root.children.Add(i + 1);
            return root;
        }

        private static List<AuthoredConditionNode> Tree(params AuthoredConditionNode[] children)
        {
            var list = new List<AuthoredConditionNode> { All(children) };
            list.AddRange(children);
            return list;
        }

        private static AuthoredHint Hint(string id, string text) => new AuthoredHint { id = id, text = text };

        private static List<AuthoredSymbol> Bank()
            => ChapterArt.GlyphIds.Select((id, i) => new AuthoredSymbol { id = id, displayText = "ABCDEF"[i].ToString() }).ToList();

        private static LevelAsset Save(string id, ChapterFixture fixture)
        {
            var path = LevelRoot + id + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<LevelAsset>();
            AssetDatabase.CreateAsset(asset, path);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fixture), asset);
            // ScriptableObject references do not survive JSON overwrite, so assign them explicitly.
            var so = new SerializedObject(asset);
            var materials = so.FindProperty("optics").FindPropertyRelative("materials");
            materials.arraySize = fixture.opticalMaterialIds.Count;
            for (var i = 0; i < fixture.opticalMaterialIds.Count; i++)
            {
                var materialPath = "Assets/Naghsh/Content/Materials/" + fixture.opticalMaterialIds[i] + ".asset";
                OpticalMaterialAsset material;
                if (!materialCache.TryGetValue(fixture.opticalMaterialIds[i], out material))
                    material = AssetDatabase.LoadAssetAtPath<OpticalMaterialAsset>(materialPath);
                if (material == null) throw new InvalidOperationException("Missing optical material " + fixture.opticalMaterialIds[i]);
                materials.GetArrayElementAtIndex(i).objectReferenceValue = material;
            }
            var physical = so.FindProperty("physicalMaterials");
            physical.arraySize = fixture.physicalMaterialIds.Count;
            for (var i = 0; i < fixture.physicalMaterialIds.Count; i++)
            {
                var physicalPath = "Assets/Naghsh/Content/Materials/" + fixture.physicalMaterialIds[i] + ".asset";
                var material = AssetDatabase.LoadAssetAtPath<PhysicalMaterialAsset>(physicalPath);
                if (material == null) throw new InvalidOperationException("Missing physical material " + fixture.physicalMaterialIds[i]);
                physical.GetArrayElementAtIndex(i).objectReferenceValue = material;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            asset.CreateDefinition();
            return asset;
        }

        [Serializable]
        private sealed class ChapterFixture
        {
            public string levelId, displayName;
            public int schemaVersion = 1, contentRevision = 1;
            public List<AuthoredEntity> entities = new List<AuthoredEntity>();
            public List<AuthoredSymbol> symbols = new List<AuthoredSymbol>();
            public List<string> answerSymbolIds = new List<string>();
            public bool answerOrdered = true;
            public List<AuthoredHint> hints = new List<AuthoredHint>();
            public List<AuthoredSnapTarget> snapTargets = new List<AuthoredSnapTarget>();
            public List<AuthoredVariable> variables = new List<AuthoredVariable>();
            public List<AuthoredRule> rules = new List<AuthoredRule>();
            public List<AuthoredSequence> sequences = new List<AuthoredSequence>();
            public List<string> timerIds = new List<string>();
            public List<AuthoredForceField> forceFields = new List<AuthoredForceField>();
            public float maximumEnvironmentalForce = 200;
            public AuthoredOptics optics = new AuthoredOptics();
            public AuthoredLiquids liquids = new AuthoredLiquids();
            public AuthoredPhysicsWorld physicsWorld = new AuthoredPhysicsWorld();
            public List<string> opticalMaterialIds = new List<string>();
            public List<string> physicalMaterialIds = new List<string>();
        }

        private static void Opaque(ChapterFixture fixture, string id, string owner, Vector2[] points, string material)
            => fixture.optics.surfaces.Add(new AuthoredOpticalSurface
            {
                id = id, ownerId = owner, materialId = material, shape = OpticalShape.Polygon,
                castsShadow = true, points = points.Select(p => new Vector2(p.x, p.y)).ToList()
            });

        // ---- level 1: the fish and its shadow ---------------------------------------------------

        private static Vector2[] Ellipse(float rx, float ry, int count)
        {
            var result = new Vector2[count];
            for (var i = 0; i < count; i++)
            {
                var a = i * Mathf.PI * 2f / count;
                result[i] = new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            }
            return result;
        }

        private static LevelAsset ShadowLevel(Dictionary<string, GameObject> prefabs, Dictionary<string, OpticalMaterialAsset> materials)
        {
            var fixture = new ChapterFixture
            {
                levelId = "chapter-01-shadow", displayName = "The Fish and Its Shadow",
                symbols = Bank(), answerSymbolIds = new List<string> { "glyph-wave" },
                hints = new List<AuthoredHint>
                {
                    Hint("h1", "The lamp is the only thing in this room that will move."),
                    Hint("h2", "Drag the lamp until the fish's shadow fills the engraved medallion."),
                    Hint("h3", "Hold the lamp low and to the left of the niche; the shadow must sit inside the marks.")
                }
            };
            var lamp = new Vector2(-190f, 320f);
            const float correctX = -260f, correctY = 60f, wallX = 210f;
            var fish = new Vector2(0f, 60f);
            var body = Ellipse(104f, 56f, 14);
            var tail = new[] { new Vector2(-96, 0), new Vector2(-160, 46), new Vector2(-160, -46) };
            var fin = new[] { new Vector2(-4, 46), new Vector2(52, 54), new Vector2(10, 92) };

            var room = Entity(prefabs, "room", "room", 0, 0, 700, 800);
            fixture.entities.Add(room);
            fixture.entities.Add(Entity(prefabs, "fish", "fish", fish.x, fish.y, 340, 240));
            var lampEntity = Entity(prefabs, "lamp", "lamp", lamp.x, lamp.y, 160, 200);
            lampEntity.interactions.drag.enabled = true; lampEntity.interactions.drag.bounded = true;
            lampEntity.interactions.drag.minimum = new Vector2(-330, 40); lampEntity.interactions.drag.maximum = new Vector2(-330 + 170, 360);
            lampEntity.interactions.drag.startThreshold = 4; lampEntity.interactions.drag.returnOnInvalidDrop = false;
            lampEntity.interactions.snappable = true; lampEntity.interactions.snapTargetIds.Add("lamp-mark");
            fixture.entities.Add(lampEntity);
            fixture.entities.Add(Entity(prefabs, "clue", "glint", 210, 30, 150, 150, false));
            // The engraved mark shows where the lamp belongs; the shadow still decides success.
            fixture.snapTargets.Add(new AuthoredSnapTarget
            {
                id = "lamp-mark", position = new Vector2(correctX, correctY), positionTolerance = 60f,
                exclusive = true, entityIds = new List<string> { "lamp" }
            });

            fixture.optics.sources.Add(new AuthoredOpticalSource
            {
                id = "lamp-light", ownerId = "lamp", kind = OpticalSourceKind.Point, enabled = true,
                intensity = 1f, range = 1400f, rgb = new Vector3(1f, 0.92f, 0.72f)
            });
            Opaque(fixture, "fish-body", "fish", body, "opaque-stone");
            Opaque(fixture, "fish-tail", "fish", tail, "opaque-stone");
            Opaque(fixture, "fish-fin", "fish", fin, "opaque-stone");

            // Samples are the bucket projection of interior fish points from the authored lamp pose,
            // so the visible shadow and the declarative samples describe the same geometry.
            var light = new Vector2(correctX, correctY);
            var interior = new[] { new Vector2(10, 0), new Vector2(50, 18), new Vector2(-40, -16), new Vector2(60, -12), new Vector2(0, 0), new Vector2(30, 44) };
            var samples = new List<AuthoredShadowSample>();
            foreach (var offset in interior)
            {
                var world = fish + offset;
                var k = (wallX - light.x) / (world.x - light.x);
                samples.Add(new AuthoredShadowSample { position = new Vector2(0, light.y + (world.y - light.y) * k - 78f), mustBeShadowed = true });
            }
            samples.Add(new AuthoredShadowSample { position = new Vector2(0, 50), mustBeShadowed = true });
            samples.Add(new AuthoredShadowSample { position = new Vector2(0, -42), mustBeShadowed = true });
            // The unshadowed samples sit beyond the tail's own outline; a misplaced lamp darkens them.
            samples.Add(new AuthoredShadowSample { position = new Vector2(0, 252), mustBeShadowed = false });
            samples.Add(new AuthoredShadowSample { position = new Vector2(0, -298), mustBeShadowed = false });
            fixture.optics.shadows.Add(new AuthoredShadowReceiver
            {
                id = "shadow-fish", position = new Vector2(wallX, 78f), coverageThreshold = 0.8f, minimumLight = 0.1f,
                hysteresis = 0.02f, samples = samples
            });
            fixture.opticalMaterialIds.Add("opaque-stone");

            fixture.rules.Add(new AuthoredRule
            {
                id = "shadow-aligns-the-glyph", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityMoved, entityId = "lamp" },
                conditions = Tree(new AuthoredConditionNode { kind = ConditionKind.ShadowPatternMatches, referenceId = "shadow-fish", boolean = true }),
                actions = new List<AuthoredAction>
                {
                    Action(ActionKind.RevealEntity, "clue"), Action(ActionKind.RevealSymbol, reference: "glyph-wave"),
                    Action(ActionKind.RequestSound, text: "shadow-aligned"), Action(ActionKind.RequestFeedback, "clue", text: "clue-revealed")
                }
            });
            return Save(fixture.levelId, fixture);
        }

        // ---- level 2: the broken tile ----------------------------------------------------------

        private static LevelAsset TileLevel(Dictionary<string, GameObject> prefabs)
        {
            var fixture = new ChapterFixture
            {
                levelId = "chapter-02-tile", displayName = "The Broken Tile",
                symbols = Bank(), answerSymbolIds = new List<string> { "glyph-star" },
                hints = new List<AuthoredHint>
                {
                    Hint("h1", "Four shards of one tile are scattered on the workbench."),
                    Hint("h2", "Tap a shard to turn it, then drag it onto a faint outline. Only a straight shard fits."),
                    Hint("h3", "Each shard belongs in its own corner; the medallion only reads when all four are flat.")
                }
            };
            fixture.entities.Add(Entity(prefabs, "room", "workbench", 0, 0, 700, 800));
            fixture.entities.Add(Entity(prefabs, "tile-ghost", "tile-ghost", 0, 60, 380, 380));
            var starts = new[] { new Vector2(-225, -170), new Vector2(-75, -230), new Vector2(75, -170), new Vector2(225, -230) };
            var targets = new[] { new Vector2(-75, 135), new Vector2(75, 135), new Vector2(-75, -15), new Vector2(75, -15) };
            var rotations = new[] { 180f, 90f, 270f, 90f };
            for (var i = 0; i < 4; i++)
            {
                var shard = Entity(prefabs, "shard-" + i, "tile-part-" + i, starts[i].x, starts[i].y, 150, 150, true, rotations[i]);
                shard.interactions.tappable = true;
                shard.interactions.drag.enabled = true; shard.interactions.drag.bounded = true;
                shard.interactions.drag.minimum = new Vector2(-330, -360); shard.interactions.drag.maximum = new Vector2(330, 300);
                shard.interactions.drag.startThreshold = 6; shard.interactions.drag.returnOnInvalidDrop = true;
                shard.interactions.rotation.enabled = true; shard.interactions.rotation.continuous = false;
                shard.interactions.rotation.onTap = true; shard.interactions.rotation.increment = 90;
                shard.interactions.snappable = true; shard.interactions.snapTargetIds.Add("tile-" + i);
                shard.interactions.gesturePreference = GesturePreference.Drag;
                fixture.entities.Add(shard);
                fixture.snapTargets.Add(new AuthoredSnapTarget
                {
                    id = "tile-" + i, position = targets[i], requireRotation = true, rotation = 0f,
                    positionTolerance = 46f, rotationTolerance = 14f, lockOnSnap = true, exclusive = true,
                    entityIds = new List<string> { "shard-" + i }
                });
            }
            fixture.entities.Add(Entity(prefabs, "clue", "glint", 0, 60, 170, 170, false));
            var conditions = new List<AuthoredConditionNode>();
            for (var i = 0; i < 4; i++) conditions.Add(new AuthoredConditionNode { kind = ConditionKind.SnappedTo, entityId = "shard-" + i, referenceId = "tile-" + i });
            fixture.rules.Add(new AuthoredRule
            {
                id = "tile-reassembled", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntitySnapped },
                conditions = Tree(conditions.ToArray()),
                actions = new List<AuthoredAction>
                {
                    Action(ActionKind.RevealEntity, "clue"), Action(ActionKind.RevealSymbol, reference: "glyph-star"),
                    Action(ActionKind.RequestSound, text: "tile-complete"), Action(ActionKind.RequestFeedback, "clue", text: "clue-revealed")
                }
            });
            return Save(fixture.levelId, fixture);
        }

        // ---- level 3: whispers of the wind -----------------------------------------------------

        private static LevelAsset WindLevel(Dictionary<string, GameObject> prefabs, GameObject blank)
        {
            var fixture = new ChapterFixture
            {
                levelId = "chapter-03-wind", displayName = "Whispers of the Wind",
                symbols = Bank(), answerSymbolIds = new List<string> { "glyph-seed", "glyph-gate" },
                hints = new List<AuthoredHint>
                {
                    Hint("h1", "The stone's carving is there; the leaves are simply resting on it."),
                    Hint("h2", "Tap the fan to raise a wind across the courtyard."),
                    Hint("h3", "All four leaves must leave the stone. Lighter leaves move first.")
                }
            };
            fixture.entities.Add(Entity(prefabs, "room", "courtyard", 0, 0, 700, 800));
            fixture.entities.Add(Entity(prefabs, "inscription", "inscription", 0, -150, 440, 240));
            fixture.entities.Add(Entity(prefabs, "clue", "glint", 0, -150, 170, 170, false));
            var fan = Entity(prefabs, "fan", "fan", 250, 250, 190, 190);
            fan.interactions.tappable = true; fan.interactions.toggleable = true; fan.interactions.toggleOnTap = true;
            fan.interactions.states.AddRange(new[] { "still", "moving" });
            fan.initialLogicalState = "still"; fan.initiallyInteractionEnabled = true;
            fixture.entities.Add(fan);

            var leaves = new[]
            {
                new { id = "leaf-0", art = "leaf-0", at = new Vector2(-140, -60), mass = .30f, response = 1.35f },
                new { id = "leaf-1", art = "leaf-1", at = new Vector2(-30, -95), mass = .42f, response = 1.0f },
                new { id = "leaf-2", art = "leaf-2", at = new Vector2(70, -70), mass = .55f, response = .75f },
                new { id = "leaf-3", art = "leaf-0", at = new Vector2(160, -110), mass = .70f, response = .55f }
            };
            foreach (var leaf in leaves)
            {
                var entity = Entity(prefabs, leaf.id, leaf.art, leaf.at.x, leaf.at.y, 110, 84);
                entity.physics.enabled = true; entity.physics.mode = PhysicsBodyMode.Dynamic;
                entity.physics.materialId = "wood"; entity.physics.mass = leaf.mass; entity.physics.useMaterialMass = false;
                entity.physics.gravityEnabled = true; entity.physics.gravityScale = 1f;
                entity.physics.freezeRotation = true; entity.physics.angularDamping = .4f; entity.physics.linearDamping = .05f;
                entity.physics.windResponse = leaf.response;
                entity.physics.colliders = new List<AuthoredPhysicsCollider>
                {
                    new AuthoredPhysicsCollider { id = "shape", kind = PhysicsColliderKind.Circle, radius = 34, overrideMaterial = true, friction = .04f, restitution = .1f }
                };
                fixture.entities.Add(entity);
            }
            var floor = Entity(prefabs, "court-floor", "blank", 0, -330, 700, 40);
            floor.prefab = blank; floor.assetId = "blank"; floor.interactions = new AuthoredInteractions();
            floor.physics.enabled = true; floor.physics.mode = PhysicsBodyMode.Static; floor.physics.materialId = "stone";
            floor.physics.gravityEnabled = false; floor.physics.gravityScale = 0f;
            floor.physics.colliders = new List<AuthoredPhysicsCollider> { new AuthoredPhysicsCollider { id = "shape", kind = PhysicsColliderKind.Box, size = new Vector2(700, 40) } };
            fixture.entities.Add(floor);
            var zone = Entity(prefabs, "leaf-zone", "blank", -20, -80, 420, 290);
            zone.prefab = blank; zone.assetId = "blank";
            zone.physics.enabled = true; zone.physics.mode = PhysicsBodyMode.Static; zone.physics.materialId = "stone";
            zone.physics.gravityEnabled = false; zone.physics.gravityScale = 0f;
            zone.physics.colliders = new List<AuthoredPhysicsCollider>
            { new AuthoredPhysicsCollider { id = "zone", kind = PhysicsColliderKind.Box, size = new Vector2(420, 290), isTrigger = true } };
            fixture.entities.Add(zone);

            fixture.forceFields.Add(new AuthoredForceField
            {
                id = "wind", enabled = false, kind = ForceFieldKind.Wind, region = ForceRegion.Rectangle,
                position = new Vector2(-20, -80), direction = new Vector2(1f, 0.18f), strength = 3.4f, size = new Vector2(460, 300),
                entityIds = leaves.Select(l => l.id).ToList(), falloff = ForceFalloff.Constant, maximumForce = 40
            });
            fixture.maximumEnvironmentalForce = 60;
            fixture.physicalMaterialIds.AddRange(new[] { "wood", "stone" });

            fixture.rules.Add(new AuthoredRule
            {
                id = "fan-raises-wind", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityStateChanged, entityId = "fan", stateName = "moving" },
                actions = new List<AuthoredAction> { Action(ActionKind.EnableField, reference: "wind"), Action(ActionKind.RequestSound, text: "wind") }
            });
            fixture.rules.Add(new AuthoredRule
            {
                id = "fan-drops-wind", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityStateChanged, entityId = "fan", stateName = "still" },
                actions = new List<AuthoredAction> { Action(ActionKind.DisableField, reference: "wind") }
            });
            var cleared = new List<AuthoredConditionNode>();
            foreach (var leaf in leaves)
                cleared.Add(new AuthoredConditionNode { kind = ConditionKind.PhysicsInsideTrigger, entityId = leaf.id, otherEntityId = "leaf-zone", boolean = false });
            cleared.Add(new AuthoredConditionNode { kind = ConditionKind.Visible, entityId = "clue", boolean = false });
            var revealActions = new List<AuthoredAction>
            {
                Action(ActionKind.RevealEntity, "clue"), Action(ActionKind.RevealSymbol, reference: "glyph-seed"),
                Action(ActionKind.RevealSymbol, reference: "glyph-gate"), Action(ActionKind.RequestSound, text: "inscription"),
                Action(ActionKind.RequestFeedback, "clue", text: "clue-revealed")
            };
            fixture.rules.Add(new AuthoredRule
            {
                id = "leaves-cleared", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityExitedForceField, fieldId = "wind" },
                conditions = Tree(cleared.ToArray()), actions = revealActions
            });
            var swept = cleared.Select(c => new AuthoredConditionNode
            { kind = c.kind, entityId = c.entityId, otherEntityId = c.otherEntityId, boolean = c.boolean }).ToList();
            fixture.rules.Add(new AuthoredRule
            {
                id = "leaves-cleared-late", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityMoved, entityId = "leaf-3" },
                conditions = Tree(swept.ToArray()),
                actions = new List<AuthoredAction>
                {
                    Action(ActionKind.RevealEntity, "clue"), Action(ActionKind.RevealSymbol, reference: "glyph-seed"),
                    Action(ActionKind.RevealSymbol, reference: "glyph-gate"), Action(ActionKind.RequestFeedback, "clue", text: "clue-revealed")
                }
            });
            return Save(fixture.levelId, fixture);
        }

        // ---- level 4: the orosi window ---------------------------------------------------------

        private static LevelAsset WindowLevel(Dictionary<string, GameObject> prefabs, Dictionary<string, OpticalMaterialAsset> materials)
        {
            var fixture = new ChapterFixture
            {
                levelId = "chapter-04-orosi", displayName = "The Orosi Window",
                symbols = Bank(), answerSymbolIds = new List<string> { "glyph-eye" },
                hints = new List<AuthoredHint>
                {
                    Hint("h1", "The window's light is white; the rosette wants a colder green."),
                    Hint("h2", "Two glass panes rest on the sill. Each frame is carved with the mark it accepts."),
                    Hint("h3", "Seat the sun-marked pane in the first frame and the leaf-marked pane in the second; the rosette needs both.")
                }
            };
            fixture.entities.Add(Entity(prefabs, "room", "orosi", 0, 0, 700, 800));
            fixture.entities.Add(Entity(prefabs, "rosette", "rosette", ChapterArt.RosetteCentre.x, ChapterArt.RosetteCentre.y, 150, 150));
            fixture.entities.Add(Entity(prefabs, "clue", "glint", ChapterArt.RosetteCentre.x, ChapterArt.RosetteCentre.y, 200, 200, false));

            var panels = new[]
            {
                (id: "amber-pane", art: "glass-amber", material: "optics-amber-glass", slot: "glass-sun", start: new Vector2(-250, -150)),
                (id: "leaf-pane", art: "glass-turquoise", material: "optics-leaf-glass", slot: "glass-leaf", start: new Vector2(-70, -180)),
                (id: "rose-pane", art: "glass-rose", material: "optics-rose-glass", slot: "none", start: new Vector2(110, -180)),
                (id: "indigo-pane", art: "glass-indigo", material: "optics-indigo-glass", slot: "none", start: new Vector2(280, -150))
            };
            // Seats sit on the light path between the window and the rosette, ordered along the beam.
            var slots = new Dictionary<string, Vector2>
            { { "glass-sun", new Vector2(-100, 120) }, { "glass-leaf", new Vector2(60, 120) } };
            foreach (var panel in panels)
            {
                var entity = Entity(prefabs, panel.id, panel.art, panel.start.x, panel.start.y, 132, 170);
                entity.interactions.drag.enabled = true; entity.interactions.drag.bounded = true;
                entity.interactions.drag.minimum = new Vector2(-330, -350); entity.interactions.drag.maximum = new Vector2(330, 250);
                entity.interactions.drag.startThreshold = 6; entity.interactions.drag.returnOnInvalidDrop = true;
                // Every pane can be tried in either carved frame; the carved marks say which fits.
                entity.interactions.snappable = true;
                entity.interactions.snapTargetIds.AddRange(new[] { "glass-sun", "glass-leaf" });
                fixture.entities.Add(entity);
                fixture.optics.surfaces.Add(new AuthoredOpticalSurface
                {
                    id = panel.id + "-surface", ownerId = panel.id, materialId = panel.material,
                    shape = OpticalShape.Box, width = 132, height = 170, castsShadow = true
                });
            }
            foreach (var slot in slots)
                fixture.snapTargets.Add(new AuthoredSnapTarget
                {
                    id = slot.Key, position = slot.Value, positionTolerance = 70f, lockOnSnap = true,
                    exclusive = true
                });
            fixture.optics.sources.Add(new AuthoredOpticalSource
            {
                id = "window-light", kind = OpticalSourceKind.Point, enabled = true,
                position = new Vector2(-190, 120), intensity = 1f, range = 1800f, rgb = Vector3.one
            });
            fixture.optics.receivers.Add(new AuthoredLightReceiver
            {
                id = "rosette-receiver", ownerId = "rosette", position = Vector2.zero, radius = 28f,
                minimumIntensity = .12f, colorTolerance = .12f, duration = 0, expectColor = true,
                expectedColor = new Vector3(.2f, 1f, .09f)
            });
            foreach (var material in new[] { "optics-amber-glass", "optics-leaf-glass", "optics-rose-glass", "optics-indigo-glass" })
                fixture.opticalMaterialIds.Add(material);
            fixture.opticalMaterialIds.Add("opaque-wood");

            fixture.rules.Add(new AuthoredRule
            {
                id = "rosette-lights", trigger = new AuthoredTrigger { kind = PuzzleEventKind.LightReceiverActivated, receiverId = "rosette-receiver" },
                conditions = Tree(new AuthoredConditionNode { kind = ConditionKind.ReceiverColorMatches, referenceId = "rosette-receiver", boolean = true }),
                actions = new List<AuthoredAction>
                {
                    Action(ActionKind.RevealEntity, "clue"), Action(ActionKind.RevealSymbol, reference: "glyph-eye"),
                    Action(ActionKind.RequestSound, text: "orosi-lit"), Action(ActionKind.RequestFeedback, "clue", text: "clue-revealed")
                }
            });
            return Save(fixture.levelId, fixture);
        }

        // ---- level 5: the forgotten cistern ----------------------------------------------------

        private static LevelAsset CisternLevel(Dictionary<string, GameObject> prefabs, GameObject blank)
        {
            var fixture = new ChapterFixture
            {
                levelId = "chapter-05-cistern", displayName = "The Forgotten Cistern",
                symbols = Bank(), answerSymbolIds = new List<string> { "glyph-star", "glyph-wave" },
                hints = new List<AuthoredHint>
                {
                    Hint("h1", "The small basin is not enough to lift the little boat."),
                    Hint("h2", "Open the brass valve, then let the spring above the basin run."),
                    Hint("h3", "Keep both the valve and the spring open; the level must rise above the stone shelf.")
                }
            };
            fixture.entities.Add(Entity(prefabs, "room", "cistern", 0, 0, 700, 800));
            fixture.entities.Add(Entity(prefabs, "basin-vessel", "vessel-small", -190, -190, 240, 300));
            fixture.entities.Add(Entity(prefabs, "tank-vessel", "vessel-large", 130, -190, 280, 360));
            fixture.entities.Add(Entity(prefabs, "clue", "glint", 130, 120, 170, 170, false));
            var valve = Entity(prefabs, "valve-handle", "valve", 300, 250, 130, 130);
            valve.interactions.tappable = true; valve.interactions.toggleable = true; valve.interactions.toggleOnTap = true;
            valve.interactions.states.AddRange(new[] { "closed", "open" }); valve.initialLogicalState = "closed";
            fixture.entities.Add(valve);
            var spring = Entity(prefabs, "spring-tap", "valve", -300, 250, 130, 130);
            spring.interactions.tappable = true; spring.interactions.toggleable = true; spring.interactions.toggleOnTap = true;
            spring.interactions.states.AddRange(new[] { "closed", "open" }); spring.initialLogicalState = "closed";
            fixture.entities.Add(spring);

            var shelf = Entity(prefabs, "tank-shelf", "blank", 130, -72, 220, 24);
            shelf.prefab = blank; shelf.assetId = "blank";
            shelf.physics.enabled = true; shelf.physics.mode = PhysicsBodyMode.Static; shelf.physics.materialId = "stone";
            shelf.physics.gravityEnabled = false; shelf.physics.gravityScale = 0f;
            shelf.physics.colliders = new List<AuthoredPhysicsCollider> { new AuthoredPhysicsCollider { id = "shape", kind = PhysicsColliderKind.Box, size = new Vector2(220, 24) } };
            fixture.entities.Add(shelf);

            var boat = Entity(prefabs, "boat", "float", 130, -20, 110, 110);
            boat.physics.enabled = true; boat.physics.mode = PhysicsBodyMode.Dynamic; boat.physics.materialId = "wood";
            boat.physics.mass = 1.2f; boat.physics.gravityEnabled = true; boat.physics.gravityScale = 1f;
            boat.physics.freezeRotation = true; boat.physics.linearDamping = .2f; boat.physics.angularDamping = .4f;
            boat.physics.overrideLiquidResponse = true;
            boat.physics.liquidResponse = new AuthoredLiquidResponse
            { enabled = true, displacedVolume = 1.4, multiplier = 1.6, resistance = 1.2, size = new Vector2(44, 44), maximumForce = 80 };
            boat.physics.colliders = new List<AuthoredPhysicsCollider>
            { new AuthoredPhysicsCollider { id = "shape", kind = PhysicsColliderKind.Circle, radius = 22, overrideMaterial = true, friction = .2f } };
            fixture.entities.Add(boat);

            fixture.physicalMaterialIds.AddRange(new[] { "wood", "stone" });
            fixture.liquids.liquids.Add(new AuthoredLiquid { id = "water" });
            fixture.liquids.containers.Add(new AuthoredLiquidContainer
            { id = "basin", capacity = 8, initialVolume = 4, position = new Vector2(-190, -190), size = new Vector2(240, 300) });
            fixture.liquids.containers.Add(new AuthoredLiquidContainer
            { id = "tank", capacity = 10, initialVolume = 0, position = new Vector2(130, -190), size = new Vector2(260, 300) });
            fixture.liquids.sources.Add(new AuthoredLiquidSource
            { id = "spring", targetId = "basin", rate = 1.2, supply = 6, infinite = false, enabled = false });
            fixture.liquids.connections.Add(new AuthoredLiquidConnection
            { id = "flow", sourceId = "basin", destinationId = "tank", rate = 1.4, enabled = true, valveId = "valve-main" });
            fixture.liquids.valves.Add(new AuthoredLiquidValve { id = "valve-main", opening = 0, maximumRate = 100 });
            fixture.liquids.receivers.Add(new AuthoredLiquidReceiver
            { id = "boat-floats", kind = LiquidReceiverKind.Submerged, targetId = "tank", entityId = "boat", threshold = .6, comparison = ComparisonOperator.GreaterOrEqual });

            fixture.rules.Add(new AuthoredRule
            {
                id = "valve-open", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityStateChanged, entityId = "valve-handle", stateName = "open" },
                actions = new List<AuthoredAction> { Action(ActionKind.OpenLiquidValve, reference: "valve-main"), Action(ActionKind.RequestSound, text: "valve-open") }
            });
            fixture.rules.Add(new AuthoredRule
            {
                id = "valve-closed", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityStateChanged, entityId = "valve-handle", stateName = "closed" },
                actions = new List<AuthoredAction> { Action(ActionKind.CloseLiquidValve, reference: "valve-main") }
            });
            fixture.rules.Add(new AuthoredRule
            {
                id = "spring-on", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityStateChanged, entityId = "spring-tap", stateName = "open" },
                actions = new List<AuthoredAction> { Action(ActionKind.EnableLiquidSource, reference: "spring"), Action(ActionKind.RequestSound, text: "spring") }
            });
            fixture.rules.Add(new AuthoredRule
            {
                id = "spring-off", trigger = new AuthoredTrigger { kind = PuzzleEventKind.EntityStateChanged, entityId = "spring-tap", stateName = "closed" },
                actions = new List<AuthoredAction> { Action(ActionKind.DisableLiquidSource, reference: "spring") }
            });
            fixture.rules.Add(new AuthoredRule
            {
                id = "boat-lifts", trigger = new AuthoredTrigger { kind = PuzzleEventKind.LiquidThresholdEntered, liquidTargetId = "boat-floats" },
                conditions = Tree(new AuthoredConditionNode { kind = ConditionKind.LiquidSubmerged, entityId = "boat", referenceId = "tank", number = .6, comparison = ComparisonOperator.GreaterOrEqual }),
                actions = new List<AuthoredAction>
                {
                    Action(ActionKind.RevealEntity, "clue"), Action(ActionKind.RevealSymbol, reference: "glyph-star"),
                    Action(ActionKind.RevealSymbol, reference: "glyph-wave"), Action(ActionKind.RequestSound, text: "cistern-solved"),
                    Action(ActionKind.RequestFeedback, "clue", text: "clue-revealed")
                }
            });
            return Save(fixture.levelId, fixture);
        }

        // ---- scene wiring ----------------------------------------------------------------------

        private static void WireScene(string[] levelPaths, string symbolPath, string socketPath)
        {
            var scene = EditorSceneManager.OpenScene(FoundationTools.ScenePath);
            var controller = UnityEngine.Object.FindAnyObjectByType<GameplayController>();
            if (controller == null) throw new InvalidOperationException("The gameplay controller is missing from the shared scene.");
            var so = new SerializedObject(controller);
            var production = so.FindProperty("productionLevels");
            production.arraySize = levelPaths.Length;
            for (var i = 0; i < levelPaths.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>(levelPaths[i]);
                if (asset == null) throw new InvalidOperationException("Missing production level " + levelPaths[i]);
                production.GetArrayElementAtIndex(i).objectReferenceValue = asset;
            }
            var symbols = AssetDatabase.LoadAssetAtPath<SymbolLibraryAsset>(symbolPath);
            var sockets = AssetDatabase.LoadAssetAtPath<SocketLibraryAsset>(socketPath);
            if (symbols == null || sockets == null) throw new InvalidOperationException("Missing chapter libraries.");
            so.FindProperty("symbolLibrary").objectReferenceValue = symbols;
            so.FindProperty("socketLibrary").objectReferenceValue = sockets;
            var background = GameObject.Find("Background");
            if (background != null)
            {
                var pageProperty = so.FindProperty("pageBackground");
                if (pageProperty != null) pageProperty.objectReferenceValue = background.GetComponent<UnityEngine.UI.Image>();
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
