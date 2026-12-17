using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using NUnit.Framework;
namespace Naghsh.Tests
{
    public sealed class RuleEngineTests
    {
        private static EntityDefinition E(string id = "a",float x = 0,float y = 0,float angle = 0,bool visible = true,bool locked = false) => new EntityDefinition(id,"piece",x,y,visible,angle,100,100,
            initialLogicalState:"off",initiallyLocked:locked,interactions:new InteractionDefinition(tap:new TapCapability(),drag:new DragCapability(),
                rotation:new RotationCapability(onTap:true,continuous:false),toggle:new ToggleCapability(new[] { "off","on" },false),snap:new SnapCapability(new[] { "target" })));
        private static readonly VariableDefinition[] Variables = { new VariableDefinition("count",VariableValue.Int(0)),new VariableDefinition("flag",VariableValue.Bool(false)),new VariableDefinition("amount",VariableValue.Real(0)) };
        private static ActionDefinition Set(int n) => new ActionDefinition(ActionKind.SetVariable,referenceId:"count",value:VariableValue.Int(n));
        private static ActionDefinition Add(int n = 1) => new ActionDefinition(ActionKind.AddVariable,referenceId:"count",value:VariableValue.Int(n));
        private static EventTriggerDefinition Tap(string entity = "a") => new EventTriggerDefinition(PuzzleEventKind.EntityTapped,entityId:entity);
        private static RuleDefinition Rule(string id,ActionDefinition[] actions,EventTriggerDefinition trigger = null,ConditionDefinition condition = null,RulePolicy policy = RulePolicy.Once,int priority = 0,int max = 1,double cooldown = 0,bool enabled = true) =>
            new RuleDefinition(id,trigger ?? Tap(),actions,condition,enabled,priority,policy,max,cooldown);
        private static LevelDefinition Level(IEnumerable<RuleDefinition> rules = null,IEnumerable<SequenceDefinition> sequences = null,RuleLimits limits = null,IEnumerable<EntityDefinition> entities = null,IEnumerable<VariableDefinition> variables = null) =>
            new LevelDefinition("test",1,1,"Test",entities ?? new[] { E(),E("b",50),E("c",200) },new[] { new SymbolDefinition("S","S") },new AnswerDefinition(new[] { "S" }),
                snapTargets:new[] { new SnapTargetDefinition("target",0,0,100,0,180) },variables:variables ?? Variables,rules:rules,sequences:sequences,timerIds:new[] { "t1","t2" },ruleLimits:limits);
        private static GameSession Session(LevelDefinition definition,ManualGameplayClock clock = null)
        { var s = new GameSession(clock); s.Initialize(); s.Load(definition); s.Start(); return s; }
        private static void PublishTap(GameSession s,string entity = "a") => s.Publish(new EntityTappedEvent(s.State.LevelId,entity),s.Generation);
        private static int Count(GameSession s) => s.State.Variables["count"].Integer;
        private static bool Eval(GameSession s,ConditionDefinition c) => RuleConditions.Evaluate(c,s.Rules.Context);

        [Test] public void EventsAreQueuedUntilAnExplicitBoundaryAndSecondaryRulesAreNotRecursive()
        {
            var parent = Rule("parent",new[] { Set(1),Add(2) });
            var secondary = Rule("secondary",new[] { new ActionDefinition(ActionKind.SetVariable,referenceId:"flag",value:VariableValue.Bool(true)) },
                new EventTriggerDefinition(PuzzleEventKind.VariableChanged,variableId:"count",value:VariableValue.Int(1)),
                new ConditionDefinition(ConditionKind.Integer,referenceId:"count",number:3));
            using (var s = Session(Level(new[] { parent,secondary })))
            {
                var executed = new List<string>(); var depth = 0; var maxDepth = 0;
                s.EventRaised += e => { depth++; maxDepth = Math.Max(maxDepth,depth); if (e is RuleExecutedEvent r) executed.Add(r.RuleId); s.ProcessRules(); depth--; };
                // Do not install a reentrant observer until after enqueue, to isolate the normal producer boundary.
                s.Publish(new EntityTappedEvent("test","b"),s.Generation); // Nonmatching source cannot execute parent.
                Assert.AreEqual(0,Count(s));
                PublishTap(s); // Publishing callbacks cannot pump the engine; the explicit boundary below does.
                s.ProcessRules(); Assert.AreEqual(3,Count(s)); Assert.IsTrue(s.State.Variables["flag"].Boolean);
                CollectionAssert.AreEqual(new[] { "parent","secondary" },executed); Assert.AreEqual(1,maxDepth);
            }
            using (var s = Session(Level(new[] { parent }))) { PublishTap(s); Assert.AreEqual(0,Count(s)); s.ProcessRules(); Assert.AreEqual(3,Count(s)); }
        }
        [Test] public void PriorityAndAuthoredOrderAreStableAndConditionsUseLatestState()
        {
            var rules = new[] { Rule("low",new[] { Add(100) },condition:new ConditionDefinition(ConditionKind.Integer,referenceId:"count",number:12),priority:-1),
                Rule("first",new[] { Set(1) },priority:10),Rule("second",new[] { Add(11) },priority:10) };
            using (var s = Session(Level(rules)))
            {
                var ids = new List<string>(); s.EventRaised += e => { if (e is RuleExecutedEvent r) ids.Add(r.RuleId); };
                PublishTap(s); s.ProcessRules(); CollectionAssert.AreEqual(new[] { "first","second","low" },ids); Assert.AreEqual(112,Count(s));
            }
        }
        [Test] public void EventFiltersReadTypedPayloadsAndDoNotMatchOtherSources()
        {
            Assert.IsTrue(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.EntitySnapped,"a","target",boolean:true),new EntitySnappedEvent("test","a","target",true)));
            Assert.IsFalse(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.EntitySnapped,"b","target"),new EntitySnappedEvent("test","a","target",true)));
            Assert.IsTrue(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.EntityStateChanged,"a",stateName:"on"),new EntityStateChangedEvent("test","a","off","on")));
            Assert.IsFalse(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.DragEnded,boolean:true),new DragEndedEvent("test","a",false)));
            Assert.IsTrue(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.EntityRotated,number:90,tolerance:.1),new EntityRotatedEvent("test","a",0,90.05f)));
            Assert.IsTrue(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.OverlapStarted,"a",otherEntityId:"b",number:.5,comparison:ComparisonOperator.GreaterOrEqual),new OverlapChangedEvent(true,"test","a","b",.75f)));
            Assert.IsFalse(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.TimerElapsed,timerId:"t2"),new TimerElapsedEvent("test","t1")));
            Assert.IsTrue(RuleEventMatcher.Matches(new EventTriggerDefinition(PuzzleEventKind.SymbolRevealed,symbolId:"S"),new SymbolRevealedEvent("test","S")));
        }
        [Test] public void NestedAndOrNotAreSideEffectFree()
        {
            using (var s = Session(Level()))
            {
                var condition = new ConditionDefinition(ConditionKind.All,children:new[] {
                    new ConditionDefinition(ConditionKind.Any,children:new[] { new ConditionDefinition(ConditionKind.Visible,"a"),new ConditionDefinition(ConditionKind.Boolean,referenceId:"flag") }),
                    new ConditionDefinition(ConditionKind.Not,children:new[] { new ConditionDefinition(ConditionKind.Locked,"a") }) });
                Assert.IsTrue(Eval(s,condition)); Assert.IsTrue(Eval(s,condition)); Assert.AreEqual(0,Count(s)); Assert.IsFalse(s.State.Entities["a"].Locked);
            }
        }
        [Test] public void PositionAngleDistanceAndBoundingBoxConditionsUseAuthoritativeState()
        {
            using (var s = Session(Level(entities:new[] { E(angle:350),E("b",50) })))
            {
                Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.Position,"a",referenceId:"target",tolerance:0)));
                Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.Rotation,"a",number:0,tolerance:10)));
                Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.Rotation,"a",referenceId:"target",tolerance:10)));
                Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.Distance,"a","b",number:50,tolerance:0)));
                Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.Overlap,"a","b",number:.1)));
                s.Interactions.MoveEntity("a",-200,0); Assert.IsFalse(Eval(s,new ConditionDefinition(ConditionKind.Overlap,"a","b",number:0)));
                Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.NamedState,"a",stateName:"off")));
                s.Interactions.SnapEntity("b","target"); Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.SnappedTo,"b",referenceId:"target")));
                Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.TargetOccupied,referenceId:"target")));
            }
        }
        [TestCase(ComparisonOperator.Equal,3,3,true)] [TestCase(ComparisonOperator.NotEqual,3,4,true)]
        [TestCase(ComparisonOperator.Less,3,4,true)] [TestCase(ComparisonOperator.LessOrEqual,3,3,true)]
        [TestCase(ComparisonOperator.Greater,4,3,true)] [TestCase(ComparisonOperator.GreaterOrEqual,3,3,true)]
        public void IntegerOperators(ComparisonOperator op,int actual,int expected,bool result)
        { using (var s = Session(Level())) { s.Rules.SetVariable("count",VariableValue.Int(actual)); Assert.AreEqual(result,Eval(s,new ConditionDefinition(ConditionKind.Integer,referenceId:"count",number:expected,comparison:op))); } }
        [Test] public void VariableTypesToleranceAndActualChangeEventsAreEnforced()
        {
            using (var s = Session(Level()))
            {
                var changes = new List<VariableChangedEvent>(); s.EventRaised += e => { if (e is VariableChangedEvent v) changes.Add(v); };
                Assert.IsFalse(s.Rules.SetVariable("count",VariableValue.Real(1))); Assert.IsFalse(s.Rules.SetVariable("amount",VariableValue.Real(float.NaN)));
                Assert.IsTrue(s.Rules.SetVariable("amount",VariableValue.Real(1.01f))); s.Rules.SetVariable("amount",VariableValue.Real(1.01f));
                Assert.AreEqual(1,changes.Count); Assert.AreEqual(VariableValue.Real(0),changes[0].PreviousValue);
                Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.Float,referenceId:"amount",number:1,tolerance:.02)));
                Assert.IsFalse(Eval(s,new ConditionDefinition(ConditionKind.Float,referenceId:"amount",number:1,tolerance:.001)));
                s.Rules.SetVariable("flag",VariableValue.Bool(true)); Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.Boolean,referenceId:"flag")));
            }
        }
        [TestCase(true,0)] [TestCase(false,1)]
        public void SequencesTrackOrderAndOptionallyResetOnInvalidRelevantEvents(bool reset,int expected)
        {
            var sequence = new SequenceDefinition("seq",new[] { Tap("a"),Tap("b") },reset);
            using (var s = Session(Level(sequences:new[] { sequence })))
            {
                PublishTap(s); s.ProcessRules(); Assert.AreEqual(1,s.State.Sequences["seq"].Progress);
                s.Publish(new EntityMovedEvent("test","a",0,0),s.Generation); s.ProcessRules(); Assert.AreEqual(1,s.State.Sequences["seq"].Progress);
                PublishTap(s,"c"); s.ProcessRules(); Assert.AreEqual(expected,s.State.Sequences["seq"].Progress);
                if (reset) { PublishTap(s); s.ProcessRules(); }
                PublishTap(s,"b"); s.ProcessRules(); Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.SequenceComplete,referenceId:"seq")));
                Assert.IsTrue(Eval(s,new ConditionDefinition(ConditionKind.SequenceProgress,referenceId:"seq",number:2)));
                Eval(s,new ConditionDefinition(ConditionKind.SequenceComplete,referenceId:"seq")); Assert.AreEqual(2,s.State.Sequences["seq"].Progress);
            }
        }
        [Test] public void ResetSequenceActionAndRuleEnableStateAreRuntimeOnly()
        {
            var seq = new SequenceDefinition("seq",new[] { Tap() });
            var disabled = Rule("disabled",new[] { Add() },enabled:false);
            var enable = Rule("enable",new[] { new ActionDefinition(ActionKind.EnableRule,referenceId:"disabled"),new ActionDefinition(ActionKind.ResetSequence,referenceId:"seq") },priority:10);
            using (var s = Session(Level(new[] { disabled,enable },new[] { seq })))
            {
                PublishTap(s); s.ProcessRules(); Assert.AreEqual(1,Count(s)); Assert.AreEqual(0,s.State.Sequences["seq"].Progress);
                Assert.IsFalse(disabled.Enabled); Assert.IsTrue(s.State.Rules["disabled"].Enabled);
                s.Reset(); Assert.IsFalse(s.State.Rules["disabled"].Enabled); Assert.AreEqual(0,s.State.Rules["disabled"].ExecutionCount);
            }
        }
        [TestCase(RulePolicy.Once,1)] [TestCase(RulePolicy.Repeat,4)] [TestCase(RulePolicy.Bounded,2)]
        public void ExecutionPoliciesReserveCountersBeforeEffects(RulePolicy policy,int expected)
        {
            using (var s = Session(Level(new[] { Rule("r",new[] { Add() },policy:policy,max:2) })))
            { for (var i = 0; i < 4; i++) PublishTap(s); s.ProcessRules(); Assert.AreEqual(expected,Count(s)); Assert.AreEqual(expected,s.State.Rules["r"].ExecutionCount); }
        }
        [Test] public void CooldownsUseGameplayTimeAndRespectPauseWithoutCatchup()
        {
            var clock = new ManualGameplayClock();
            using (var s = Session(Level(new[] { Rule("r",new[] { Add() },policy:RulePolicy.Cooldown,cooldown:2) }),clock))
            {
                PublishTap(s); s.ProcessRules(); PublishTap(s); s.ProcessRules(); Assert.AreEqual(1,Count(s));
                s.SetPaused(true); clock.Advance(100); s.SetPaused(false); PublishTap(s); s.ProcessRules(); Assert.AreEqual(1,Count(s));
                clock.Advance(2); PublishTap(s); s.ProcessRules(); Assert.AreEqual(2,Count(s));
            }
        }
        [Test] public void RuntimeActionFailureStopsRemainingActionsWithoutRollback()
        {
            var actions = new[] { Set(5),new ActionDefinition(ActionKind.SnapEntity,"b","target"),new ActionDefinition(ActionKind.RevealSymbol,referenceId:"S") };
            using (var s = Session(Level(new[] { Rule("failure",actions) })))
            {
                s.Interactions.SnapEntity("a","target"); RuleExecutedEvent executed = null; RuleDiagnosticEvent diagnostic = null;
                s.EventRaised += e => { if (e is RuleExecutedEvent r) executed = r; if (e is RuleDiagnosticEvent d) diagnostic = d; };
                PublishTap(s); s.ProcessRules(); Assert.AreEqual(5,Count(s)); Assert.IsEmpty(s.State.RevealedSymbols);
                Assert.IsFalse(executed.Succeeded); StringAssert.Contains("Action 1",diagnostic.Message); Assert.AreEqual(1,s.State.Rules["failure"].ExecutionCount);
                PublishTap(s); s.ProcessRules(); Assert.AreEqual(1,s.State.Rules["failure"].ExecutionCount);
            }
        }
        [Test] public void InfiniteSecondaryEventChainsStopWithDiagnosticAndResetRecovers()
        {
            var rule = Rule("cycle",new[] { Add() },new EventTriggerDefinition(PuzzleEventKind.VariableChanged,variableId:"count"),policy:RulePolicy.Repeat);
            var definition = Level(new[] { rule },limits:new RuleLimits(5,20));
            Assert.IsNotEmpty(RuleValidator.Warnings(definition));
            using (var s = Session(definition))
            {
                s.Rules.SetVariable("count",VariableValue.Int(1)); s.ProcessRules(); Assert.IsTrue(s.Rules.Faulted); Assert.AreEqual(6,Count(s));
                Assert.AreEqual(0,s.Rules.QueuedEventCount); Assert.AreEqual(0,s.Rules.Scheduler.Count); StringAssert.Contains("Maximum rule executions",s.Rules.LastDiagnostic);
                s.ProcessRules(); Assert.AreEqual(6,Count(s)); s.Reset(); Assert.IsFalse(s.Rules.Faulted); Assert.AreEqual(0,Count(s));
            }
        }
        [Test] public void QueueCapacityStopsStaleWorkRatherThanFreezing()
        {
            using (var s = Session(Level(new[] { Rule("r",new[] { Add() },policy:RulePolicy.Repeat) },limits:new RuleLimits(100,2))))
            { PublishTap(s); PublishTap(s); PublishTap(s); Assert.IsTrue(s.Rules.Faulted); Assert.AreEqual(0,s.Rules.QueuedEventCount); Assert.AreEqual(0,Count(s)); }
        }
        [Test] public void DiagnosticEventsCannotBecomeRecursiveTriggers()
        {
            var invalid = Level(new[] { Rule("bad",new[] { Add() },new EventTriggerDefinition(PuzzleEventKind.RuleExecuted)) });
            Assert.That(LevelValidator.Validate(invalid),Has.Some.Contains("unsupported trigger"));
            using (var s = Session(Level(new[] { Rule("r",new[] { Add() },policy:RulePolicy.Repeat) })))
            { s.Publish(new RuleExecutedEvent("test","r",true,1),s.Generation); s.ProcessRules(); Assert.AreEqual(0,Count(s)); }
        }
        [Test] public void TimersExecuteInDueThenStartOrderAndZeroDelayWaitsForNextPump()
        {
            var clock = new ManualGameplayClock();
            var rules = new[] { Rule("start",new[] { new ActionDefinition(ActionKind.StartTimer,referenceId:"t2",duration:1),new ActionDefinition(ActionKind.StartTimer,referenceId:"t1",duration:1) },new EventTriggerDefinition(PuzzleEventKind.Started)),
                Rule("elapsed",new[] { Add() },new EventTriggerDefinition(PuzzleEventKind.TimerElapsed),policy:RulePolicy.Repeat) };
            using (var s = Session(Level(rules),clock))
            {
                var timers = new List<string>(); s.EventRaised += e => { if (e is TimerElapsedEvent t) timers.Add(t.TimerId); };
                s.ProcessRules(); clock.Advance(.5); s.ProcessRules(); Assert.AreEqual(0,Count(s));
                clock.Advance(.5); s.ProcessRules(); CollectionAssert.AreEqual(new[] { "t2","t1" },timers); Assert.AreEqual(2,Count(s));
            }
            using (var s = Session(Level(new[] { Rule("start",new[] { new ActionDefinition(ActionKind.StartTimer,referenceId:"t1",duration:0) },new EventTriggerDefinition(PuzzleEventKind.Started)),
                Rule("done",new[] { Add() },new EventTriggerDefinition(PuzzleEventKind.TimerElapsed)) })))
            { s.ProcessRules(); Assert.AreEqual(0,Count(s)); s.ProcessRules(); Assert.AreEqual(1,Count(s)); }
        }
        [Test] public void CancelledTimersPauseAndLifecycleBoundariesDiscardOldGenerations()
        {
            var clock = new ManualGameplayClock();
            var rules = new[] { Rule("start",new[] { new ActionDefinition(ActionKind.StartTimer,referenceId:"t1",duration:1) },new EventTriggerDefinition(PuzzleEventKind.Started)),
                Rule("cancel",new[] { new ActionDefinition(ActionKind.CancelTimer,referenceId:"t1") }),
                Rule("elapsed",new[] { Add() },new EventTriggerDefinition(PuzzleEventKind.TimerElapsed)) };
            using (var s = Session(Level(rules),clock))
            {
                s.ProcessRules(); PublishTap(s); s.ProcessRules(); clock.Advance(2); s.ProcessRules(); Assert.AreEqual(0,Count(s));
                s.Reset(); s.ProcessRules(); var generation = s.Generation; var old = s.Rules;
                s.SetPaused(true); clock.Advance(100); s.ProcessRules(); Assert.AreEqual(1,s.Rules.Scheduler.Count);
                s.SetPaused(false); s.ProcessRules(); Assert.AreEqual(0,Count(s)); clock.Advance(1); s.ProcessRules(); Assert.AreEqual(1,Count(s));
                s.Reset(); Assert.IsFalse(s.Publish(new TimerElapsedEvent("test","t1"),generation)); old.Process(); Assert.AreEqual(0,Count(s));
                s.ProcessRules(); Assert.IsTrue(s.Complete()); clock.Advance(5); s.ProcessRules(); Assert.AreEqual(0,Count(s)); Assert.AreEqual(0,s.Rules.Scheduler.Count);
                Assert.IsFalse(s.Publish(new TimerElapsedEvent("test","t1"),s.Generation));
            }
        }
        [Test] public void StateCommandsAndPresentationRequestsRemainDomainEvents()
        {
            var rules = new[] { Rule("effects",new[] { new ActionDefinition(ActionKind.HideEntity,"a"),new ActionDefinition(ActionKind.LockEntity,"a"),new ActionDefinition(ActionKind.UnlockEntity,"a"),
                new ActionDefinition(ActionKind.DisableInteraction,"a"),new ActionDefinition(ActionKind.EnableInteraction,"a"),new ActionDefinition(ActionKind.RevealEntity,"a"),
                new ActionDefinition(ActionKind.SetPosition,"a",x:20,y:30),new ActionDefinition(ActionKind.SetRotation,"a",angle:90),new ActionDefinition(ActionKind.SetState,"a",text:"on"),
                new ActionDefinition(ActionKind.RevealSymbol,referenceId:"S"),new ActionDefinition(ActionKind.RevealSymbol,referenceId:"S"),
                new ActionDefinition(ActionKind.RequestSound,text:"tone"),new ActionDefinition(ActionKind.RequestFeedback,"a",text:"flash") }) };
            using (var s = Session(Level(rules)))
            {
                var events = new List<PuzzleEvent>(); s.EventRaised += events.Add; PublishTap(s); s.ProcessRules();
                var e = s.State.Entities["a"]; Assert.IsTrue(e.Visible); Assert.IsFalse(e.Locked); Assert.IsTrue(e.InteractionEnabled); Assert.AreEqual(20,e.X); Assert.AreEqual(30,e.Y); Assert.AreEqual(90,e.Rotation); Assert.AreEqual("on",e.LogicalState);
                Assert.AreEqual(2,events.OfType<PresentationRequestEvent>().Count()); Assert.AreEqual(1,events.OfType<SymbolRevealedEvent>().Count()); Assert.AreEqual(LevelStatus.Started,s.State.Status);
                Assert.AreEqual(2,events.OfType<EntityVisibilityChangedEvent>().Count()); Assert.AreEqual(2,events.OfType<EntityLockChangedEvent>().Count());
            }
        }
        [Test] public void IndependentSessionsAndResetRestoreAllRuleState()
        {
            var definition = Level(new[] { Rule("r",new[] { Add(),new ActionDefinition(ActionKind.RevealSymbol,referenceId:"S") },policy:RulePolicy.Repeat) });
            using (var a = Session(definition)) using (var b = Session(definition))
            {
                PublishTap(a); a.ProcessRules(); Assert.AreEqual(1,Count(a)); Assert.AreEqual(0,Count(b)); Assert.IsEmpty(b.State.RevealedSymbols);
                a.Reset(); Assert.AreEqual(0,Count(a)); Assert.AreEqual(0,a.State.Rules["r"].ExecutionCount); Assert.IsEmpty(a.State.RevealedSymbols); Assert.AreEqual(0,definition.Variables[0].InitialValue.Integer);
            }
        }
        [Test] public void EquivalentDiscreteEventSequencesProduceIdenticalResults()
        {
            var definition = Level(new[] { Rule("r",new[] { Add() },policy:RulePolicy.Repeat),Rule("b",new[] { Add(2) },Tap("b"),policy:RulePolicy.Repeat) });
            using (var a = Session(definition)) using (var b = Session(definition))
            {
                foreach (var id in new[] { "a","b","c","a","b" }) { PublishTap(a,id); a.ProcessRules(); PublishTap(b,id); b.ProcessRules(); }
                Assert.AreEqual(Count(a),Count(b)); Assert.AreEqual(6,Count(a));
            }
        }
        [TestCase("duplicate","Duplicate rule")] [TestCase("entity","unknown entity")] [TestCase("variable","unknown variable")]
        [TestCase("symbol","unknown symbol")] [TestCase("state","invalid state name")] [TestCase("target","unknown snap target")]
        [TestCase("filter","unsupported timer event filter")] [TestCase("group","malformed logical")] [TestCase("duration","duration")]
        [TestCase("policy","execution policy")] [TestCase("type","incompatible variable")] [TestCase("capability","requires Draggable")]
        [TestCase("limits","processing limits")] [TestCase("timer","unknown timer")] [TestCase("sequence","unknown sequence")]
        [TestCase("condition-type","incompatible variable condition")] [TestCase("float","finite")]
        public void AuthoredDefinitionsRejectInvalidContentBeforeLoad(string variant,string fragment)
        {
            var rules = new[] { Rule("r",new[] { Add() }) }; var entities = new[] { E() }; var limits = new RuleLimits();
            switch (variant)
            {
                case "duplicate": rules = new[] { rules[0],rules[0] }; break;
                case "entity": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.HideEntity,"missing") }) }; break;
                case "variable": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.SetVariable,referenceId:"missing") }) }; break;
                case "symbol": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.RevealSymbol,referenceId:"missing") }) }; break;
                case "state": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.SetState,"a",text:"bad") }) }; break;
                case "target": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.SnapEntity,"a","missing") }) }; break;
                case "filter": rules = new[] { Rule("r",new[] { Add() },new EventTriggerDefinition(PuzzleEventKind.EntityTapped,timerId:"t1")) }; break;
                case "group": rules = new[] { Rule("r",new[] { Add() },condition:new ConditionDefinition(ConditionKind.Not)) }; break;
                case "duration": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.StartTimer,referenceId:"t1",duration:-1) }) }; break;
                case "policy": rules = new[] { Rule("r",new[] { Add() },policy:RulePolicy.Bounded,max:0) }; break;
                case "type": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.SetVariable,referenceId:"count",value:VariableValue.Bool(true)) }) }; break;
                case "capability": entities = new[] { new EntityDefinition("a","piece") }; rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.SetPosition,"a") }) }; break;
                case "limits": limits = new RuleLimits(0,0); break;
                case "timer": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.StartTimer,referenceId:"missing") }) }; break;
                case "sequence": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.ResetSequence,referenceId:"missing") }) }; break;
                case "condition-type": rules = new[] { Rule("r",new[] { Add() },condition:new ConditionDefinition(ConditionKind.Float,referenceId:"count")) }; break;
                case "float": rules = new[] { Rule("r",new[] { new ActionDefinition(ActionKind.SetVariable,referenceId:"amount",value:VariableValue.Real(float.NaN)) }) }; break;
            }
            var invalid = Level(rules,entities:entities,limits:limits); Assert.That(LevelValidator.Validate(invalid),Has.Some.Contains(fragment));
            using (var s = Session(Level())) { var original = s.State; Assert.Throws<ArgumentException>(() => s.Load(invalid)); Assert.AreSame(original,s.State); }
        }
        [Test] public void InspectorTreesRejectCyclesUnreachableNodesAndInvalidIndices()
        {
            var nodes = new List<AuthoredConditionNode> { new AuthoredConditionNode { kind = ConditionKind.Not,children = new List<int> { 0 } } };
            Assert.Throws<ArgumentException>(() => AuthoredConditionNode.SnapshotTree(nodes,"test"));
            nodes[0].children[0] = 9; Assert.Throws<ArgumentException>(() => AuthoredConditionNode.SnapshotTree(nodes,"test"));
            nodes[0].children.Clear(); nodes.Add(new AuthoredConditionNode { kind = ConditionKind.Visible,entityId = "a" });
            Assert.Throws<ArgumentException>(() => AuthoredConditionNode.SnapshotTree(nodes,"test"));
        }
        [Test] public void DefinitionsCopyAuthoredListsAndConditionTreesAreBounded()
        {
            var actions = new[] { Add() }; var rule = Rule("r",actions); actions[0] = Set(99); Assert.AreEqual(ActionKind.AddVariable,rule.Actions[0].Kind);
            ConditionDefinition node = new ConditionDefinition(ConditionKind.Visible,"a");
            for (var i = 0; i < 17; i++) node = new ConditionDefinition(ConditionKind.Not,children:new[] { node });
            Assert.That(LevelValidator.Validate(Level(new[] { Rule("deep",new[] { Add() },condition:node) })),Has.Some.Contains("depth"));
        }
        [TestCase(10,1000)] [TestCase(100,1000)]
        public void MeasureRepresentativeIndexedWorkload(int ruleCount,int events)
        {
            var rules = Enumerable.Range(0,ruleCount).Select(i => Rule("r"+i,new[] { Add() },policy:RulePolicy.Repeat)).ToArray();
            using (var s = Session(Level(rules)))
            {
                var allocated = GC.GetAllocatedBytesForCurrentThread(); var watch = Stopwatch.StartNew();
                for (var i = 0; i < events; i++) { PublishTap(s); s.ProcessRules(); }
                watch.Stop(); allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
                Assert.AreEqual(ruleCount*events,Count(s)); Assert.IsFalse(s.Rules.Faulted);
                TestContext.Out.WriteLine($"RULE_WORKLOAD rules={ruleCount} events={events} executions={ruleCount*events} elapsed_ms={watch.Elapsed.TotalMilliseconds:F3} allocated_bytes={(allocated == 0 ? "unavailable" : allocated.ToString())}");
                var candidates = s.Rules.TotalCandidateEvaluations;
                for (var i = 0; i < events; i++) { s.Publish(new EntityMovedEvent("test","a",i,0),s.Generation); s.ProcessRules(); }
                Assert.AreEqual(candidates,s.Rules.TotalCandidateEvaluations);
            }
        }
    }
}
