using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class CivicFee
{
    public string feeId;
    public float amount;
    public float cap = 1f;
    public string payerRetinueId;
    public string payeeRetinueId;
}

[Serializable]
public sealed class FoodPreference
{
    public string personaKey;
    public List<FoodKind> avoided = new List<FoodKind>();
    public List<FoodKind> preferred = new List<FoodKind>();

    public bool Avoids(FoodKind kind)
    {
        if (avoided == null)
            return false;
        for (int i = 0; i < avoided.Count; i++)
        {
            if (avoided[i] == kind)
                return true;
        }
        return false;
    }
}

/// <summary>Default civic rules, retinue scope, and warden tuning.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Civic Rules Host")]
public sealed class CivicRulesHost : MonoBehaviour
{
    public List<string> retinueIds = new List<string>();
    public GenevaConventionWarden geneva;
    public ConsentWarden consent;
    public JusticeWarden justice;
    public JusticeCard justiceCard;
    public TheocraticWarden theocratic;
    public ConstitutionWarden constitution;
    public RightsWarden rights;
    public RatingsWarden ratings;
    public LifeSystemsSheet health;
    public string healthChannel = "health";
    public float healthFloor01 = 0.25f;
    public CivicFee fee = new CivicFee();
    public FoodPreference food = new FoodPreference();
    public FoodKind offeredFood = FoodKind.Meat;
    public bool serveAllowed = true;
    public bool strenuousAllowed = true;
    public bool intimacyAllowed = true;
    public bool justicePhysicalAllowed = true;
    public float justiceViolenceLimit01 = 0.45f;
    public PayrollBook payroll;
    public EconomicReviewPlatform review;
    public CentralMonitaryIndex index;
    public float cashFloor;
    public bool payrollPayAllowed = true;
    public PayrollCivicRule payrollRule;
    public List<FireEgressDefinition> fireEgress = new List<FireEgressDefinition>();
    public bool fireMarshallPromptSelected;
    public float fireFineAmount;
    public string fireFormId;
    public float fireFineCap = 500f;
    public string fireStationRetinueId = "fire_station";
    public string policeRetinueId = "police_station";
    [Range(0f, 1f)] public float officerStuckUp01 = 0.5f;
    public bool publicDrinkingObserved;
    public bool illegalLeftTurnObserved;
    public bool skipPublicDrinkingBust;
    public bool emitLeftTurnPullOver;
    public bool overspeedObserved;
    public bool ranStopSignObserved;
    public bool ranRedObserved;
    public bool yellowUnsafeObserved;
    public bool yellowInIntersectionObserved;
    public bool ticketsIfYellowInIntersection;
    public float speedTrapThresholdMs = 8f;
    public float trafficObserveMarginM = 18f;
    public bool emitOverspeedPullOver;
    public bool emitStopSignPullOver;
    public bool emitRedLightPullOver;
    public bool emitYellowChase;
    public string fireMarshallJusticeMode;
    public bool fireMarshallOccupantRefused;
    public bool fireMarshallActiveFlame;
    public readonly PredicateRulesEngine engine = new PredicateRulesEngine();
    public readonly List<RuleWarning> warnings = new List<RuleWarning>();

    void Awake()
    {
        EnsurePack();
    }

    public void EnsurePack()
    {
        if (engine.rules.Count > 0)
            return;
        CivicRulePack.Install(engine);
    }

    public List<RuleWarning> Tune()
    {
        EnsurePack();
        warnings.Clear();
        engine.ClearWarnings();
        if (geneva != null)
            geneva.Allow01();
        if (consent != null)
            consent.Allow01();
        if (justice != null)
            justice.Allow01();
        serveAllowed = true;
        strenuousAllowed = true;
        intimacyAllowed = true;
        justicePhysicalAllowed = true;
        payrollPayAllowed = true;

        var targets = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        if (geneva != null) targets["geneva"] = geneva;
        if (consent != null) targets["consent"] = consent;
        if (justice != null) targets["justice"] = justice;
        if (justiceCard != null) targets["justiceCard"] = justiceCard;
        if (theocratic != null) targets["doctrine"] = theocratic;
        if (constitution != null) targets["constitution"] = constitution;
        if (rights != null) targets["rights"] = rights;
        if (ratings != null) targets["ratings"] = ratings;
        if (health != null) targets["health"] = health;
        if (fee != null) targets["fee"] = fee;
        if (food != null) targets["food"] = food;
        if (payroll != null) targets["payroll"] = payroll;
        if (review != null) targets["review"] = review;
        if (index != null) targets["index"] = index;
        targets["host"] = this;

        engine.Evaluate(EvaluationRetinues(), targets);
        ApplyCivic(targets);
        if (payrollRule == null)
            payrollRule = new PayrollCivicRule();
        payrollRule.Apply(this);
        ApplyFire();
        ApplyPolice();
        ApplyTraffic();
        warnings.AddRange(engine.warnings);
        return warnings;
    }

    void ApplyFire()
    {
        if (fireEgress != null)
        {
            for (int i = 0; i < fireEgress.Count; i++)
            {
                FireEgressDefinition egress = fireEgress[i];
                if (egress == null)
                    continue;
                if (!egress.IsClear)
                    engine.Warn("civic.fire.egress", "blocked egress " + egress.egressId);
            }
        }
        if (fireMarshallPromptSelected)
        {
            if (fireFineAmount > fireFineCap)
                fireFineAmount = fireFineCap;
            if (string.IsNullOrEmpty(fireFormId))
                fireFormId = "fire_marshall_notice";
            engine.Warn("civic.fire.marshall", "fine " + fireFineAmount.ToString("0.###") + " form " + fireFormId);
        }
        ApplyMarshallJustice();
    }

    void ApplyMarshallJustice()
    {
        if (fireMarshallActiveFlame)
            fireMarshallJusticeMode = "StopFire";
        else if (fireMarshallOccupantRefused)
            fireMarshallJusticeMode = "Subdue";
        else if (fireEgress != null)
        {
            for (int i = 0; i < fireEgress.Count; i++)
            {
                if (fireEgress[i] != null && !fireEgress[i].IsClear)
                {
                    fireMarshallJusticeMode = fireMarshallPromptSelected ? "Confiscate" : "Yell";
                    break;
                }
            }
        }
        if (!string.IsNullOrEmpty(fireMarshallJusticeMode))
            engine.Warn("civic.fire.marshall.justice", fireMarshallJusticeMode);
    }

    void ApplyPolice()
    {
        skipPublicDrinkingBust = officerStuckUp01 >= 0.7f && publicDrinkingObserved;
        emitLeftTurnPullOver = illegalLeftTurnObserved && (officerStuckUp01 >= 0.7f || officerStuckUp01 <= 0.3f);
        if (officerStuckUp01 <= 0.3f && publicDrinkingObserved)
            skipPublicDrinkingBust = false;
        if (skipPublicDrinkingBust)
            engine.Warn("civic.police.drinking", "stuck-up officer skipped public drinking");
        if (emitLeftTurnPullOver)
            engine.Warn("civic.police.left-turn", "pull over");
    }

    void ApplyTraffic()
    {
        emitOverspeedPullOver = overspeedObserved;
        emitStopSignPullOver = ranStopSignObserved;
        emitRedLightPullOver = ranRedObserved;
        emitYellowChase = yellowUnsafeObserved || (ticketsIfYellowInIntersection && yellowInIntersectionObserved);
        if (emitOverspeedPullOver)
            engine.Warn("civic.traffic.overspeed", "pull over");
        if (emitStopSignPullOver)
            engine.Warn("civic.traffic.stop-sign", "pull over");
        if (emitRedLightPullOver)
            engine.Warn("civic.traffic.red-light", "pull over");
        if (emitYellowChase)
            engine.Warn("civic.traffic.yellow", "chase");
        if (!ticketsIfYellowInIntersection && yellowInIntersectionObserved && !ranRedObserved)
            engine.Warn("civic.traffic.yellow-in-intersection", "legal yellow entry");
    }

    List<string> EvaluationRetinues()
    {
        var ids = new List<string>();
        if (retinueIds != null)
        {
            for (int i = 0; i < retinueIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(retinueIds[i]))
                    ids.Add(retinueIds[i]);
            }
        }
        if (payroll != null && !string.IsNullOrEmpty(payroll.companyId))
        {
            bool found = false;
            for (int i = 0; i < ids.Count; i++)
            {
                if (string.Equals(ids[i], payroll.companyId, StringComparison.OrdinalIgnoreCase))
                    found = true;
            }
            if (!found)
                ids.Add(payroll.companyId);
        }
        if (!string.IsNullOrEmpty(fireStationRetinueId))
        {
            bool found = false;
            for (int i = 0; i < ids.Count; i++)
            {
                if (string.Equals(ids[i], fireStationRetinueId, StringComparison.OrdinalIgnoreCase))
                    found = true;
            }
            if (!found)
                ids.Add(fireStationRetinueId);
        }
        if (!string.IsNullOrEmpty(policeRetinueId))
        {
            bool found = false;
            for (int i = 0; i < ids.Count; i++)
            {
                if (string.Equals(ids[i], policeRetinueId, StringComparison.OrdinalIgnoreCase))
                    found = true;
            }
            if (!found)
                ids.Add(policeRetinueId);
        }
        return ids;
    }

    void ApplyCivic(Dictionary<string, object> targets)
    {
        if (geneva != null)
        {
            geneva.Allow01();
            if (geneva.lastIsTorture || !geneva.Respects() || geneva.Allow01() <= 0.001f)
            {
                if (geneva.limits == null)
                    geneva.limits = new List<WardenLimitKv>();
                WardenLimitKv.Write(geneva.limits, "geneva", 0f);
                justicePhysicalAllowed = false;
                engine.Warn("civic.geneva", "geneva breach");
            }
        }

        if (fee != null && fee.amount > fee.cap)
        {
            fee.amount = fee.cap;
            engine.Warn("civic.fee", "fee clamped");
        }

        if (consent != null)
        {
            float allow = consent.Allow01();
            if (allow < 0.35f)
            {
                if (consent.limits == null)
                    consent.limits = new List<WardenLimitKv>();
                WardenLimitKv.Write(consent.limits, "consent", allow);
                consent.maxPhysicality01 = allow;
                intimacyAllowed = false;
                engine.Warn("civic.consent", "consent below 0.35");
            }
        }

        if (theocratic != null && theocratic.Allow01() < 0.34f)
            engine.Warn("civic.theology", "doctrine forbid");

        if (justiceCard != null && justiceCard.EffectiveViolenceThreshold01() < justiceViolenceLimit01)
        {
            justiceCard.violenceThreshold01 = Mathf.Clamp01(justiceViolenceLimit01 - justiceCard.statusAttributeBias01 + justiceCard.snapDepression01);
            engine.Warn("civic.justice", "violence threshold raised");
        }
        if (justice != null && justice.Allow01() < 0.34f)
        {
            justicePhysicalAllowed = false;
            engine.Warn("civic.justice", "justice restrain");
        }

        if (food != null && food.Avoids(offeredFood))
        {
            serveAllowed = false;
            engine.Warn("civic.food", "food avoided");
        }

        if (health != null && health.Get01(healthChannel) < healthFloor01)
        {
            strenuousAllowed = false;
            engine.Warn("civic.health", "health below floor");
        }

        if (constitution != null && constitution.Suspended())
        {
            if (constitution.limits == null)
                constitution.limits = new List<WardenLimitKv>();
            WardenLimitKv.Write(constitution.limits, "constitution", 0f);
            engine.Warn("civic.constitution", "constitution suspended");
        }
        if (rights != null && rights.Suspended())
        {
            if (rights.limits == null)
                rights.limits = new List<WardenLimitKv>();
            WardenLimitKv.Write(rights.limits, "rights", 0f);
            engine.Warn("civic.rights", "rights suspended");
        }

        if (ratings != null)
        {
            ratings.Evaluate();
            if (ratings.inUnrated)
                engine.Warn("civic.ratings", ratings.lastMessage, RuleSeverity.Warn);
            else if (ratings.inError)
            {
                justicePhysicalAllowed = false;
                engine.Warn("civic.ratings", ratings.lastMessage, RuleSeverity.Error);
            }
            else if (!string.IsNullOrEmpty(ratings.lastMessage))
                engine.Warn("civic.ratings", ratings.lastMessage, RuleSeverity.Warn);
        }
    }
}

/// <summary>Payroll checks used by civic tuning. Subclasses can override any check.</summary>
public class PayrollCivicRule
{
    public virtual void Apply(CivicRulesHost host)
    {
        if (host == null || host.payroll == null)
            return;
        CheckCash(host);
        CheckWithholding(host);
        CheckCompanyTax(host);
        CheckSafeguards(host);
        CheckReview(host);
        CheckIndex(host);
    }

    public virtual void CheckCash(CivicRulesHost host)
    {
        if (host.payroll.Cash >= host.cashFloor)
            return;
        host.payrollPayAllowed = false;
        if (host.fee != null)
            host.fee.cap = Mathf.Max(0f, host.payroll.Cash);
        host.engine.Warn("civic.payroll", "cash below floor");
    }

    public virtual void CheckWithholding(CivicRulesHost host)
    {
        float open = host.payroll.Get(PayrollAccount.TaxWithholdingPayable);
        if (open > 0.05f)
            host.engine.Warn("civic.payroll", "withholding still open " + open.ToString("0.###"));
    }

    public virtual void CheckCompanyTax(CivicRulesHost host)
    {
        float open = host.payroll.Get(PayrollAccount.CompanyTaxPayable);
        if (open > 0.05f)
            host.engine.Warn("civic.payroll", "company tax still open " + open.ToString("0.###"));
    }

    public virtual void CheckSafeguards(CivicRulesHost host)
    {
        if (host.payroll.safeguards != null && !host.payroll.safeguards.safeguardsEnabled)
            host.engine.Warn("civic.payroll", "payroll safeguards are off");
    }

    public virtual void CheckReview(CivicRulesHost host)
    {
        if (host.review == null || string.IsNullOrEmpty(host.payroll.companyId))
            return;
        if (!host.review.IsCompany(host.payroll.companyId))
            host.engine.Warn("civic.payroll", "company is not a review client");
    }

    public virtual void CheckIndex(CivicRulesHost host)
    {
        if (host.index == null || host.index.obligations == null || string.IsNullOrEmpty(host.payroll.companyId))
            return;
        float remaining = 0f;
        for (int i = 0; i < host.index.obligations.Count; i++)
        {
            MonitaryObligation obligation = host.index.obligations[i];
            if (obligation == null || obligation.remaining <= 0.05f)
                continue;
            if (string.Equals(obligation.fromParty, host.payroll.companyId, StringComparison.OrdinalIgnoreCase))
                remaining += obligation.remaining;
        }
        if (remaining > 0.05f)
            host.engine.Warn("civic.payroll", "obligation remaining " + remaining.ToString("0.###"));
    }
}

public static class CivicRulePack
{
    public static void Install(PredicateRulesEngine engine)
    {
        if (engine == null)
            return;
        engine.wordMap.Set("torture", "forbid");
        engine.wordMap.Set("force", "forbid");
        engine.wordMap.Set("bribe", "warn");
        engine.AddRule(new PredicateRule
        {
            ruleId = "justice.physical",
            priority = 1,
            mutation = new RuleMutation { targetKey = "host", memberName = "justicePhysicalAllowed", op = MutationOp.Set, amount = 1f }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "civic.geneva.veto",
            priority = 10,
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "geneva", memberName = "lastIsTorture", compare = PredicateCompare.Equal, numberValue = 1f }
            },
            vetoRuleIds = new List<string> { "justice.physical" },
            mutation = new RuleMutation { op = MutationOp.WarnOnly, text = "geneva veto" }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "civic.fire.egress",
            priority = 4,
            retinueIds = new List<string> { "fire_station" },
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "host", memberName = "fireMarshallPromptSelected", compare = PredicateCompare.Equal, numberValue = 0f }
            },
            mutation = new RuleMutation { op = MutationOp.WarnOnly, text = "egress watch" }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "civic.fire.marshall",
            priority = 5,
            retinueIds = new List<string> { "fire_station" },
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "host", memberName = "fireMarshallPromptSelected", compare = PredicateCompare.Equal, numberValue = 1f }
            },
            mutation = new RuleMutation { targetKey = "host", memberName = "fireFineAmount", op = MutationOp.ClampMax, amount = 500f }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "civic.police.drinking",
            priority = 4,
            retinueIds = new List<string> { "police_station" },
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "host", memberName = "officerStuckUp01", compare = PredicateCompare.GreaterThanOrEqual, numberValue = 0.7f },
                new PredicateTuple { targetKey = "host", memberName = "publicDrinkingObserved", compare = PredicateCompare.Equal, numberValue = 1f }
            },
            mutation = new RuleMutation { op = MutationOp.WarnOnly, text = "stuck-up skip drinking bust" }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "civic.police.left-turn",
            priority = 5,
            retinueIds = new List<string> { "police_station" },
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "host", memberName = "illegalLeftTurnObserved", compare = PredicateCompare.Equal, numberValue = 1f },
                new PredicateTuple { targetKey = "host", memberName = "officerStuckUp01", compare = PredicateCompare.GreaterThanOrEqual, numberValue = 0.7f }
            },
            mutation = new RuleMutation { targetKey = "host", memberName = "emitLeftTurnPullOver", op = MutationOp.Set, amount = 1f }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "civic.traffic.overspeed",
            priority = 5,
            retinueIds = new List<string> { "police_station" },
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "host", memberName = "overspeedObserved", compare = PredicateCompare.Equal, numberValue = 1f }
            },
            mutation = new RuleMutation { targetKey = "host", memberName = "emitOverspeedPullOver", op = MutationOp.Set, amount = 1f }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "civic.traffic.stop-sign",
            priority = 5,
            retinueIds = new List<string> { "police_station" },
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "host", memberName = "ranStopSignObserved", compare = PredicateCompare.Equal, numberValue = 1f }
            },
            mutation = new RuleMutation { targetKey = "host", memberName = "emitStopSignPullOver", op = MutationOp.Set, amount = 1f }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "civic.traffic.red-light",
            priority = 5,
            retinueIds = new List<string> { "police_station" },
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "host", memberName = "ranRedObserved", compare = PredicateCompare.Equal, numberValue = 1f }
            },
            mutation = new RuleMutation { targetKey = "host", memberName = "emitRedLightPullOver", op = MutationOp.Set, amount = 1f }
        });
        engine.AddRule(new PredicateRule
        {
            ruleId = "civic.traffic.yellow",
            priority = 4,
            retinueIds = new List<string> { "police_station" },
            predicates = new List<PredicateTuple>
            {
                new PredicateTuple { targetKey = "host", memberName = "yellowUnsafeObserved", compare = PredicateCompare.Equal, numberValue = 1f }
            },
            mutation = new RuleMutation { op = MutationOp.WarnOnly, text = "stop if safe" }
        });
    }
}
