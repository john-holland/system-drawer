using System.Collections.Generic;
using Locomotion.Narrative;
using NUnit.Framework;
using UnityEngine;

public sealed class RuleInspectNode : BehaviorTreeNode
{
    public override BehaviorTreeStatus Execute(BehaviorTree tree) => BehaviorTreeStatus.Success;
}

public sealed class PredicateRulesEngineTests
{
    readonly List<Object> _owned = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = _owned.Count - 1; i >= 0; i--)
            if (_owned[i] != null)
                Object.DestroyImmediate(_owned[i]);
        _owned.Clear();
    }

    [Test]
    public void Tuple_Holds_AndMutationApplies()
    {
        var sample = new RuleSample { value = 2f };
        var engine = new PredicateRulesEngine();
        engine.AddRule(new PredicateRule
        {
            ruleId = "raise",
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "sample", memberName = "value", compare = PredicateCompare.GreaterThan, numberValue = 1f }
            },
            mutation = new RuleMutation { targetKey = "sample", memberName = "value", op = MutationOp.Add, amount = 3f }
        });
        engine.ClearWarnings();
        engine.Evaluate(new[] { "court" }, new Dictionary<string, object> { { "sample", sample } });
        Assert.AreEqual(5f, sample.value, 0.001f);
        Assert.AreEqual(2f, engine.rules[0].predicateValue, 0.001f);
    }

    [Test]
    public void Rule_OutsideRetinueSet_DoesNotRun()
    {
        var sample = new RuleSample { value = 1f };
        var engine = new PredicateRulesEngine();
        engine.AddRule(new PredicateRule
        {
            ruleId = "court-only",
            retinueIds = new List<string> { "court" },
            mutation = new RuleMutation { targetKey = "sample", memberName = "value", op = MutationOp.Set, amount = 9f }
        });
        engine.Evaluate(new[] { "kitchen" }, new Dictionary<string, object> { { "sample", sample } });
        Assert.AreEqual(1f, sample.value, 0.001f);
    }

    [Test]
    public void Veto_BlocksMutation()
    {
        var sample = new RuleSample { value = 1f };
        var engine = new PredicateRulesEngine();
        engine.AddRule(new PredicateRule
        {
            ruleId = "write",
            priority = 1,
            mutation = new RuleMutation { targetKey = "sample", memberName = "value", op = MutationOp.Set, amount = 4f }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "stop",
            priority = 5,
            vetoRuleIds = new List<string> { "write" },
            mutation = new RuleMutation { op = MutationOp.WarnOnly, text = "stop" }
        });
        engine.ClearWarnings();
        engine.Evaluate(null, new Dictionary<string, object> { { "sample", sample } });
        Assert.AreEqual(1f, sample.value, 0.001f);
        Assert.IsTrue(engine.warnings.Exists(w => w.message != null && w.message.Contains("vetoed write")));
    }

    [Test]
    public void Adjustment_ChangesHeldValueBeforeApply()
    {
        var sample = new RuleSample { value = 1f };
        var engine = new PredicateRulesEngine();
        var target = new PredicateRule
        {
            ruleId = "held",
            priority = 1,
            mutation = new RuleMutation { targetKey = "sample", memberName = "value", op = MutationOp.Add, amount = 1f }
        };
        engine.AddRule(target);
        engine.AddRule(new PredicateRule
        {
            ruleId = "adjust",
            priority = 8,
            adjustments = new List<RuleAdjustment>
            {
                new RuleAdjustment { targetRuleId = "held", setPredicateValue = true, predicateValue = 7f, addMutationAmount = true, mutationAmountDelta = 2f }
            },
            mutation = new RuleMutation { op = MutationOp.WarnOnly, text = "adjust" }
        });
        engine.Evaluate(null, new Dictionary<string, object> { { "sample", sample } });
        Assert.AreEqual(7f, target.predicateValue, 0.001f);
        Assert.AreEqual(4f, sample.value, 0.001f);
    }

    [Test]
    public void BehaviorTreeWalk_VisitsEveryChild()
    {
        var treeGo = Own(new GameObject("tree"));
        var tree = treeGo.AddComponent<BehaviorTree>();
        var root = Own(new GameObject("root")).AddComponent<RuleInspectNode>();
        var child = Own(new GameObject("child")).AddComponent<RuleInspectNode>();
        root.children.Add(child);
        tree.rootNode = root;
        var engine = new PredicateRulesEngine();
        int visited = RuleInspection.WalkBehaviorTree(tree, engine, null, new Dictionary<string, object>());
        Assert.AreEqual(2, visited);
    }

    [Test]
    public void DialogueWalk_VisitsChildren_AndMappedWordDropsOption()
    {
        var root = new DialogueNodeDto
        {
            id = "root",
            text = "hello",
            options = new List<string> { "bribe the clerk", "leave" },
            children = new List<DialogueNodeDto> { new DialogueNodeDto { id = "child", text = "later" } }
        };
        var map = new WordMutationMap();
        map.Set("bribe", "dropOption");
        var warnings = new List<RuleWarning>();
        List<DialogueNodeDto> inspected = RuleInspection.WalkDialogue(new[] { root }, map, warnings);
        Assert.AreEqual(2, RuleInspection.CountDialogue(inspected));
        Assert.AreEqual(1, inspected[0].options.Count);
        Assert.AreEqual("leave", inspected[0].options[0]);
        Assert.AreEqual(2, root.options.Count);
    }

    [Test]
    public void FourDWalk_VisitsEveryNodeInEverySlice()
    {
        var go = Own(new GameObject("sg4"));
        var generator = go.AddComponent<SpatialGenerator4D>();
        generator.sliceCount = 2;
        generator.tMin = 0f;
        generator.tMax = 10f;
        var slices = new HashSet<int>();
        int visited = SpatialGenerator4DRulesWalk.InspectCausal(generator, visit => slices.Add(visit.slice));
        Assert.GreaterOrEqual(visited, 2);
        Assert.IsTrue(slices.Contains(0));
        Assert.IsTrue(slices.Contains(1));
    }

    [Test]
    public void GenevaTorture_VetoesJusticeMutation_AndWarns()
    {
        var go = Own(new GameObject("civic"));
        var host = go.AddComponent<CivicRulesHost>();
        var geneva = go.AddComponent<GenevaConventionWarden>();
        var threat = go.AddComponent<ThreatWarden>();
        threat.lastKind = ThreatKind.Torture;
        geneva.threatWarden = threat;
        host.geneva = geneva;
        host.retinueIds.Add("court");
        host.Tune();
        Assert.IsFalse(host.justicePhysicalAllowed);
        Assert.IsTrue(host.warnings.Exists(w => w.ruleId == "civic.geneva" || (w.message != null && w.message.Contains("vetoed justice.physical"))));
    }

    [Test]
    public void AvoidedFood_IsVetoed()
    {
        var go = Own(new GameObject("food"));
        var host = go.AddComponent<CivicRulesHost>();
        host.food.avoided.Add(FoodKind.Meat);
        host.offeredFood = FoodKind.Meat;
        host.Tune();
        Assert.IsFalse(host.serveAllowed);
    }

    [Test]
    public void FeeAboveCap_IsClamped()
    {
        var go = Own(new GameObject("fee"));
        var host = go.AddComponent<CivicRulesHost>();
        host.fee.amount = 12f;
        host.fee.cap = 5f;
        host.Tune();
        Assert.AreEqual(5f, host.fee.amount, 0.001f);
    }

    [Test]
    public void Ratings_InsideTeen_StaysClear()
    {
        RatingsWarden ratings = Ratings();
        ratings.standard = RatingStandard.Esrb;
        ratings.rating = "T";
        ratings.violence01 = 0.4f;
        Assert.AreEqual(1f, ratings.Allow01(), 0.001f);
        Assert.IsFalse(ratings.inError);
        Assert.IsFalse(ratings.inUnrated);
    }

    [Test]
    public void Ratings_AboveTeen_EntersErrorMode()
    {
        RatingsWarden ratings = Ratings();
        ratings.standard = RatingStandard.Esrb;
        ratings.rating = "T";
        ratings.errorMode = true;
        ratings.violence01 = 0.6f;
        Assert.AreEqual(0f, ratings.Allow01(), 0.001f);
        Assert.IsTrue(ratings.inError);
    }

    [Test]
    public void Ratings_MoviePg13_UsesMovieLadder()
    {
        RatingsWarden ratings = Ratings();
        ratings.standard = RatingStandard.Movie;
        ratings.rating = "PG-13";
        Assert.AreEqual("PG-13", ratings.Ladder()[2]);
        Assert.AreNotEqual(ratings.CeilingFor("T", "violence01"), ratings.CeilingFor("PG-13", "violence01"));
        ratings.violence01 = 0.2f;
        Assert.AreEqual(1f, ratings.Allow01(), 0.001f);
    }

    [Test]
    public void Ratings_ErrorModeOff_WarnsWithoutError()
    {
        RatingsWarden ratings = Ratings();
        ratings.rating = "T";
        ratings.errorMode = false;
        ratings.violence01 = 0.6f;
        ratings.Allow01();
        Assert.IsFalse(ratings.inError);
        Assert.IsFalse(string.IsNullOrEmpty(ratings.lastMessage));
    }

    [Test]
    public void Ratings_UnratedSelection_WarnsWithPrefix()
    {
        AssertUnratedPrefix(RatingStandard.Esrb);
        AssertUnratedPrefix(RatingStandard.Tv);
        AssertUnratedPrefix(RatingStandard.Movie);
    }

    [Test]
    public void Ratings_SurpassingTopRated_WarnsWithoutError()
    {
        AssertSurpass(RatingStandard.Esrb, "AO");
        AssertSurpass(RatingStandard.Tv, "TV-MA");
        AssertSurpass(RatingStandard.Movie, "NC-17");
    }

    [Test]
    public void PayrollCashBelowFloor_WarnsAndClampsFeeCap()
    {
        CivicRulesHost host = PayrollHost(3f);
        host.cashFloor = 10f;
        host.fee.cap = 20f;
        host.Tune();
        Assert.IsFalse(host.payrollPayAllowed);
        Assert.AreEqual(3f, host.fee.cap, 0.001f);
        Assert.IsTrue(host.warnings.Exists(w => w.ruleId == "civic.payroll" && w.message != null && w.message.Contains("cash below floor")));
    }

    [Test]
    public void PayrollOpenWithholding_Warns()
    {
        CivicRulesHost host = PayrollHost(100f);
        Assert.IsTrue(host.payroll.PostLines(new List<PayrollLine>
        {
            new PayrollLine { account = PayrollAccount.WagesExpense, debit = 10f },
            new PayrollLine { account = PayrollAccount.TaxWithholdingPayable, credit = 10f }
        }, 1f, out _));
        host.Tune();
        Assert.IsTrue(host.warnings.Exists(w => w.message != null && w.message.Contains("withholding still open")));
    }

    [Test]
    public void PayrollSafeguardsOff_Warns()
    {
        CivicRulesHost host = PayrollHost(100f);
        host.payroll.safeguards.safeguardsEnabled = false;
        host.Tune();
        Assert.IsTrue(host.warnings.Exists(w => w.message != null && w.message.Contains("payroll safeguards are off")));
    }

    [Test]
    public void PayrollCompanyMissingFromReview_Warns()
    {
        CivicRulesHost host = PayrollHost(100f);
        host.review = Own(new GameObject("review")).AddComponent<EconomicReviewPlatform>();
        host.Tune();
        Assert.IsTrue(host.warnings.Exists(w => w.message != null && w.message.Contains("company is not a review client")));
    }

    [Test]
    public void PayrollOpenObligation_WarnsWithRemainder()
    {
        CivicRulesHost host = PayrollHost(100f);
        host.index = Own(new GameObject("index")).AddComponent<CentralMonitaryIndex>();
        host.index.obligations.Add(new MonitaryObligation
        {
            fromParty = host.payroll.companyId,
            remaining = 4.5f
        });
        host.Tune();
        Assert.IsTrue(host.warnings.Exists(w => w.message != null && w.message.Contains("obligation remaining 4.5")));
    }

    [Test]
    public void PayrollRuleSubclass_ReplacesCashCheck()
    {
        CivicRulesHost host = PayrollHost(3f);
        host.cashFloor = 10f;
        host.fee.cap = 20f;
        host.payrollRule = new OverrideCashRule();
        host.Tune();
        Assert.AreEqual(20f, host.fee.cap, 0.001f);
        Assert.IsTrue(host.payrollPayAllowed);
        Assert.IsTrue(host.warnings.Exists(w => w.message == "override cash"));
        Assert.IsFalse(host.warnings.Exists(w => w.message != null && w.message.Contains("cash below floor")));
    }

    CivicRulesHost PayrollHost(float cash)
    {
        var host = Own(new GameObject("payroll-host")).AddComponent<CivicRulesHost>();
        host.payroll = Own(new GameObject("book")).AddComponent<PayrollBook>();
        host.payroll.companyId = "acme";
        host.payroll.openingCash = cash;
        return host;
    }

    void AssertUnratedPrefix(RatingStandard standard)
    {
        RatingsWarden ratings = Ratings();
        ratings.standard = standard;
        ratings.rating = "Unrated";
        ratings.errorMode = true;
        ratings.Allow01();
        Assert.IsTrue(ratings.inUnrated);
        Assert.IsFalse(ratings.inError);
        Assert.IsTrue(ratings.lastMessage.StartsWith(RatingsWarden.UnratedPrefix));
    }

    void AssertSurpass(RatingStandard standard, string top)
    {
        RatingsWarden ratings = Ratings();
        ratings.standard = standard;
        ratings.rating = top;
        ratings.errorMode = true;
        ratings.violence01 = 0.95f;
        ratings.Allow01();
        Assert.IsTrue(ratings.inUnrated);
        Assert.IsFalse(ratings.inError);
        Assert.IsTrue(ratings.lastMessage.StartsWith(RatingsWarden.UnratedPrefix));
    }

    RatingsWarden Ratings()
    {
        return Own(new GameObject("ratings")).AddComponent<RatingsWarden>();
    }

    GameObject Own(GameObject go)
    {
        _owned.Add(go);
        return go;
    }
}

public sealed class RuleSample
{
    public float value;
}

public sealed class OverrideCashRule : PayrollCivicRule
{
    public override void CheckCash(CivicRulesHost host)
    {
        host.engine.Warn("civic.payroll", "override cash");
    }
}
