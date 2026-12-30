using System.Collections.Generic;
using Locomotion.Narrative;
using Locomotion.Open;
using NUnit.Framework;
using UnityEngine;

public sealed class PayrollSystemTests
{
    readonly List<Object> _owned = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = _owned.Count - 1; i >= 0; i--)
            if (_owned[i] != null)
                Object.DestroyImmediate(_owned[i]);
    }

    [Test]
    public void Run_Balances_AndSplitsHealthFromDental()
    {
        PayrollBook book = Book();
        PayrollEmployee person = Person();
        person.employerHealth = 80f;
        person.employeeHealth = 20f;
        person.employerDental = 30f;
        person.employeeDental = 10f;
        Assert.IsTrue(book.Post(new[] { person }, 1f, 26, null, out _));
        Assert.AreEqual(80f, book.Get(PayrollAccount.HealthCareExpense), 0.01f);
        Assert.AreEqual(30f, book.Get(PayrollAccount.DentalCareExpense), 0.01f);
        Assert.AreEqual(0f, book.Get(PayrollAccount.HealthPremiumPayable), 0.01f);
        Assert.AreEqual(100000f - 1000f - 80f - 30f, book.Cash, 0.05f);
    }

    [Test]
    public void Roth_CreditsOnlyRothPayable()
    {
        PayrollBook book = Book();
        PayrollEmployee person = Person();
        person.rothRate = 0.1f;
        book.Post(new[] { person }, 1f, 26, null, out _);
        Assert.AreEqual(100f, book.Get(PayrollAccount.RetirementPayableRoth), 0.01f);
        Assert.AreEqual(0f, book.Get(PayrollAccount.RetirementPayableTraditional), 0.01f);
    }

    [Test]
    public void Match_UsesCapAgainstTraditionalPlusRoth_AndOffPostsNothing()
    {
        PayrollBook off = Book();
        PayrollEmployee plain = Person();
        plain.traditionalRate = 0.1f;
        plain.rothRate = 0.1f;
        plain.matchOn = false;
        off.Post(new[] { plain }, 1f, 26, null, out _);
        Assert.AreEqual(0f, off.Get(PayrollAccount.RetirementMatchExpense), 0.01f);

        PayrollBook on = Book();
        plain.matchOn = true;
        on.Post(new[] { plain.Clone() }, 1f, 26, null, out _);
        Assert.AreEqual(60f, on.Get(PayrollAccount.RetirementMatchExpense), 0.01f);
    }

    [Test]
    public void EmployerRoth_SendsMatchAndNonelectiveToRoth()
    {
        PayrollBook book = Book();
        PayrollEmployee person = Person();
        person.nonelectiveRate = 0.05f;
        person.matchOn = true;
        person.traditionalRate = 0.1f;
        person.employerContributionsRoth = true;
        book.Post(new[] { person }, 1f, 26, null, out _);
        Assert.AreEqual(50f + 60f, book.Get(PayrollAccount.RetirementPayableRoth), 0.01f);
        Assert.AreEqual(100f, book.Get(PayrollAccount.RetirementPayableTraditional), 0.01f);
    }

    [Test]
    public void PercentSumPastOne_Refuses()
    {
        PayrollBook book = Book();
        PayrollEmployee person = Person();
        person.traditionalRate = 0.6f;
        person.rothRate = 0.5f;
        Assert.IsFalse(book.Post(new[] { person }, 1f, 26, null, out _));
    }

    [Test]
    public void Hsa_PostsUnlessApprovalIsNotHighDeductible()
    {
        PayrollBook open = Book();
        PayrollEmployee person = Person();
        person.hsaEmployeeRate = 0.1f;
        person.hsaEmployerRate = 0.05f;
        open.Post(new[] { person }, 1f, 26, null, out _);
        Assert.AreEqual(50f, open.Get(PayrollAccount.HsaExpense), 0.01f);
        Assert.AreEqual(150f, open.Get(PayrollAccount.HsaPayable), 0.01f);

        PayrollBook closed = Book();
        person.approval = Approval(false);
        closed.Post(new[] { person.Clone() }, 1f, 26, null, out _);
        Assert.AreEqual(0f, closed.Get(PayrollAccount.HsaExpense), 0.01f);
    }

    [Test]
    public void SpouseTier_ScalesHealth()
    {
        PayrollBook book = Book();
        PayrollEmployee person = Person();
        person.employerHealth = 100f;
        person.tier = CoverageTier.Spouse;
        person.approval = Approval(true);
        book.Post(new[] { person }, 1f, 26, null, out _);
        Assert.AreEqual(160f, book.Get(PayrollAccount.HealthCareExpense), 0.01f);
    }

    [Test]
    public void NegativeNet_RefusesUntilTheOptionIsOff()
    {
        PayrollBook book = Book();
        PayrollEmployee person = Person();
        person.employeeHealth = 500f;
        person.gross = 100f;
        Assert.IsFalse(book.Post(new[] { person }, 1f, 26, null, out _));
        book.safeguards.refuseNegativeNet = false;
        Assert.IsTrue(book.Post(new[] { person }, 2f, 26, null, out _));
    }

    [Test]
    public void Perk_PostsPromptMemo_AndSkipsWithoutInpaint()
    {
        PayrollBook book = Book();
        PayrollEmployee person = Person();
        person.perks.Add(new PerkInpaint { hasInpaint = false, employerAmount = 25f, perkId = "gym", inpaintPrompt = "paint" });
        book.Post(new[] { person }, 1f, 26, null, out _);
        Assert.AreEqual(0f, book.Get(PayrollAccount.PerkExpense), 0.01f);
        person.perks[0].hasInpaint = true;
        person.perks[0].eventType = PerkEventType.Reoccuring;
        book.Post(new[] { person }, 2f, 26, null, out string id);
        Assert.AreEqual(25f, book.Get(PayrollAccount.PerkExpense), 0.01f);
        string memo = null;
        PayrollJournalEntry entry = book.entries[book.entries.Count - 1];
        for (int i = 0; i < entry.lines.Count; i++)
            if (entry.lines[i].account == PayrollAccount.PerkExpense)
                memo = entry.lines[i].memo;
        Assert.AreEqual("gym|paint|Reoccuring", memo);
        _ = id;
    }

    [Test]
    public void DeferredPerk_StaysInPayable()
    {
        PayrollBook book = Book();
        PayrollEmployee person = Person();
        person.perks.Add(new PerkInpaint
        {
            hasInpaint = true,
            employerAmount = 15f,
            employeeAmount = 10f,
            deferToRemit = true,
            eventType = PerkEventType.Reoccuring
        });
        book.Post(new[] { person }, 1f, 26, null, out _);
        Assert.AreEqual(25f, book.Get(PayrollAccount.PerkPayable), 0.01f);
    }

    [Test]
    public void Arm_RepeatsReoccuringPerk_AndOneTimeOnlyOnce()
    {
        PayrollBook book = Book();
        PayrollSchedule schedule = Own(new GameObject("schedule").AddComponent<PayrollSchedule>());
        NarrativeCalendarAsset calendar = Own(new GameObject("cal").AddComponent<NarrativeCalendarAsset>());
        book.employees.Add(Person());
        book.employees[0].perks.Add(new PerkInpaint
        {
            perkId = "weekly",
            hasInpaint = true,
            employerAmount = 5f,
            eventType = PerkEventType.Reoccuring
        });
        book.employees[0].perks.Add(new PerkInpaint
        {
            perkId = "bonus",
            hasInpaint = true,
            employerAmount = 9f,
            eventType = PerkEventType.OneTime,
            when = new NarrativeDateTime(2026, 1, 5)
        });
        schedule.book = book;
        schedule.calendar = calendar;
        schedule.anchor = new NarrativeDateTime(2026, 1, 1);
        schedule.through = new NarrativeDateTime(2026, 1, 15);
        schedule.period = PayPeriod.Biweekly;
        schedule.Arm(null);
        int pays = CountTag(calendar, "payroll");
        Assert.AreEqual(2, pays);
        Assert.AreEqual(1, CountTag(calendar, "payroll-perk"));
        var triggered = new List<string> { "payroll-perk:" + book.companyId + ":bonus" };
        schedule.Arm(triggered);
        Assert.AreEqual(1, CountTag(calendar, "payroll-perk"));
    }

    [Test]
    public void MissingCard_LeavesVision_FutureOverrideStaysVisible()
    {
        var cardGo = new GameObject("card");
        _owned.Add(cardGo);
        HospitalHealthCareCard card = cardGo.AddComponent<HospitalHealthCareCard>();
        var sensorGo = new GameObject("eye");
        _owned.Add(sensorGo);
        Sensor sensor = sensorGo.AddComponent<Sensor>();
        sensor.sensorType = SensorType.Visual;
        sensor.sensorData.detectedObjects.Add(cardGo);
        sensor.sensorData.visualDetections.Add(new SensorData.VisualDetection { target = cardGo });
        card.data.missing = true;
        card.Refresh(0f, true);
        Assert.AreEqual(0, sensor.sensorData.detectedObjects.Count);
        Assert.IsTrue(card.hiddenFromVision);

        card.data.missing = false;
        card.data.expiryOverrideEnabled = true;
        card.data.overrideExpiry = new NarrativeDateTime(2099, 1, 1);
        float now = NarrativeCalendarMath.DateTimeToSeconds(new NarrativeDateTime(2026, 6, 1));
        card.Refresh(now, true);
        Assert.IsFalse(card.hiddenFromVision);
        Assert.IsFalse(CoverageCardVision.IsHidden(cardGo));
    }

    [Test]
    public void PatientShare_SecondVisitPaysCopay()
    {
        var card = Own(new GameObject("approval-card").AddComponent<HealthCareCoverageApprovalCard>());
        card.approval = Approval(true);
        card.approval.deductible = 100f;
        card.approval.copay = 20f;
        card.approval.outOfPocketMax = 1000f;
        Assert.AreEqual(100f, card.PatientShare(100f), 0.01f);
        Assert.AreEqual(20f, card.PatientShare(80f), 0.01f);
    }

    [Test]
    public void CoverageTopology_IncludesHealthAndOmitsMissingDental()
    {
        var healthGo = new GameObject("health");
        _owned.Add(healthGo);
        HealthCareCard health = healthGo.AddComponent<HealthCareCard>();
        health.approval = Approval(true);
        health.approval.coversHealth = true;
        var hospitalGo = new GameObject("hospital");
        _owned.Add(hospitalGo);
        health.hospitalCard = hospitalGo.AddComponent<HospitalHealthCareCard>();
        health.hospitalCard.data.printedExpiry = new NarrativeDateTime(2099, 1, 1);
        var dentalGo = new GameObject("dental");
        _owned.Add(dentalGo);
        DentalCareCard dental = dentalGo.AddComponent<DentalCareCard>();
        dental.approval = health.approval;
        dental.approval.coversDental = true;
        dental.data.missing = true;
        float now = NarrativeCalendarMath.DateTimeToSeconds(new NarrativeDateTime(2026, 1, 1));
        OpenCloseTopologyAsset topology = CoverageTopologyBt.FromCards(health, dental, now);
        _owned.Add(topology);
        bool treat = false;
        bool dentalTreat = false;
        foreach (OpenCloseTopologyNode node in topology.nodes)
        {
            if (node.nodeId == "health_treat")
                treat = true;
            if (node.nodeId == "dental_treat")
                dentalTreat = true;
        }
        Assert.IsTrue(treat);
        Assert.IsFalse(dentalTreat);
    }

    [Test]
    public void WeeklyGross_Times52_SelectsBracket()
    {
        PayrollBook book = Book();
        var retinue = new TaxRetinue
        {
            brackets = new List<TaxBracket> { new TaxBracket { filingStatus = FilingStatus.Single, incomeFloor = 50000f, rate = 0.2f } }
        };
        PayrollEmployee person = Person();
        book.Post(new[] { person }, 10f, PayrollSchedule.PeriodsPerYear(PayPeriod.Weekly), retinue, out _);
        Assert.AreEqual(200f, book.Get(PayrollAccount.TaxWithholdingPayable), 0.01f);
    }

    [Test]
    public void Resolver_RefusesMismatchedWithholding()
    {
        PayrollBook book = Book();
        EconomicReviewPlatform platform = Platform();
        var retinue = new TaxRetinue
        {
            brackets = new List<TaxBracket> { new TaxBracket { incomeFloor = 0f, rate = 0.2f } }
        };
        book.Post(new[] { Person() }, 10f, 52, retinue, out _);
        var form = new EmployerTaxForm
        {
            companyId = book.companyId,
            periodStart = 0f,
            periodEnd = 20f,
            wagesPaid = 1000f,
            taxWithheld = 1f
        };
        Assert.IsFalse(platform.AcceptEmployer(book, form));
        form.taxWithheld = 200f;
        Assert.IsTrue(platform.AcceptEmployer(book, form));
    }

    [Test]
    public void Remit_PaysGovernment_AndLeavesTheShortfallOpen()
    {
        PayrollBook book = Book(30f);
        book.safeguards.clampRates = false;
        PayrollEmployee person = Person();
        person.gross = 100f;
        person.tax = new EmployeeTaxForm { extraRate = 1f };
        Assert.IsTrue(book.Post(new[] { person }, 5f, 26, null, out _));
        EconomicReviewPlatform platform = Platform();
        CentralMonitaryIndex index = Own(new GameObject("index").AddComponent<CentralMonitaryIndex>());
        index.platform = platform;
        Assert.IsTrue(index.Remit(book, book.companyId, "irs", new[] { PayrollAccount.TaxWithholdingPayable }, 6f, MonitaryKind.PayrollRemit));
        Assert.AreEqual(30f, index.CashOf("irs"), 0.01f);
        Assert.AreEqual(1, index.obligations.Count);
        book.safeguards.requireBalance = false;
        book.PostLines(new List<PayrollLine> { new PayrollLine { account = PayrollAccount.Cash, debit = 70f } }, 7f, out _);
        index.Remit(book, book.companyId, "irs", new[] { PayrollAccount.TaxWithholdingPayable }, 8f, MonitaryKind.PayrollRemit);
        Assert.AreEqual(100f, index.CashOf("irs"), 0.01f);
        Assert.AreEqual(0, index.obligations.Count);
    }

    [Test]
    public void Arm_DoesNotRepeatATriggeredPayday()
    {
        PayrollBook book = Book();
        PayrollSchedule schedule = Own(new GameObject("schedule2").AddComponent<PayrollSchedule>());
        NarrativeCalendarAsset calendar = Own(new GameObject("cal2").AddComponent<NarrativeCalendarAsset>());
        schedule.book = book;
        schedule.calendar = calendar;
        schedule.anchor = new NarrativeDateTime(2026, 2, 1);
        schedule.through = new NarrativeDateTime(2026, 2, 1);
        schedule.period = PayPeriod.Monthly;
        schedule.Arm(null);
        string id = calendar.events[0].id;
        int before = calendar.events.Count;
        schedule.Arm(new List<string> { id });
        int same = 0;
        for (int i = 0; i < calendar.events.Count; i++)
            if (calendar.events[i].id == id)
                same++;
        Assert.AreEqual(1, same);
        Assert.LessOrEqual(calendar.events.Count, before);
    }

    [Test]
    public void InternalRevinueService_IsThePlatform_AndCrossSetIsRefused()
    {
        var go = new GameObject("irs");
        _owned.Add(go);
        InternalRevinueService service = go.AddComponent<InternalRevinueService>();
        Assert.IsInstanceOf<EconomicReviewPlatform>(service);
        Assert.IsTrue(service.AddCompany("acme"));
        Assert.IsFalse(service.AddGovernment("acme"));
    }

    [Test]
    public void Audit_FindsOverage_AndCustomPredicateKeepsAnEvenPerk()
    {
        EconomicReviewPlatform platform = Platform();
        var lines = new List<AuditItem>
        {
            new AuditItem { id = "remit", actual = 50f, allowed = 40f },
            new AuditItem { id = "perk", actual = 10f, allowed = 10f }
        };
        platform.customPredicate = item => item.id == "perk";
        List<AuditItem> found = platform.Audit(lines);
        Assert.AreEqual(2, found.Count);
    }

    [Test]
    public void DebtStep_RefilesOneBalance()
    {
        var bureau = new CreditBeurau { goalId = "debt", balance = 0.8f };
        var good = new TaxRemunerationStep { fromGoal = "debt", toGoal = "paid", amount = 0.3f, disposition = DebtDisposition.Good };
        Assert.IsTrue(bureau.Apply(good, true));
        Assert.AreEqual("paid", bureau.goalId);
        Assert.AreEqual(0.5f, bureau.balance, 0.01f);
        var bad = new TaxRemunerationStep { fromGoal = "paid", toGoal = "lien", amount = 0.2f, disposition = DebtDisposition.Bad };
        bureau.Apply(bad, true);
        Assert.AreEqual("lien", bureau.goalId);
        Assert.AreEqual(0.7f, bureau.balance, 0.01f);
    }

    [Test]
    public void Condition_SucceedsOnlyForTheSelectedStage()
    {
        var go = new GameObject("tax-agent");
        _owned.Add(go);
        TaxRemunerationTravelAgent agent = go.AddComponent<TaxRemunerationTravelAgent>();
        agent.book = Book();
        agent.steps.Add(new TaxRemunerationStep { stage = TaxCycleStage.Withhold });
        TaxCycleConditionNode node = go.AddComponent<TaxCycleConditionNode>();
        node.agent = agent;
        node.stage = TaxCycleStage.Withhold;
        Assert.AreEqual(BehaviorTreeStatus.Success, node.Execute(null));
        node.stage = TaxCycleStage.Remit;
        Assert.AreEqual(BehaviorTreeStatus.Failure, node.Execute(null));
    }

    [Test]
    public void UndoAndRestore_KeepTheEarlierPaycheck()
    {
        PayrollBook book = Book();
        PayrollEmployee person = Person();
        float before = book.Cash;
        Assert.IsTrue(book.Post(new[] { person }, 10f, 26, null, out string id));
        book.Reverse(id);
        Assert.AreEqual(before, book.Cash, 0.01f);
        book.Post(new[] { person }, 10f, 26, null, out _);
        book.Post(new[] { person }, 20f, 26, null, out _);
        book.RestoreTo(15f);
        Assert.AreEqual(1000f, book.Get(PayrollAccount.WagesExpense), 0.01f);
    }

    PayrollBook Book(float cash = 100000f)
    {
        var go = new GameObject("book");
        _owned.Add(go);
        PayrollBook book = go.AddComponent<PayrollBook>();
        book.openingCash = cash;
        book.companyId = "acme";
        book.EnsureOpen();
        return book;
    }

    EconomicReviewPlatform Platform()
    {
        var go = new GameObject("platform");
        _owned.Add(go);
        EconomicReviewPlatform platform = go.AddComponent<EconomicReviewPlatform>();
        platform.AddCompany("acme");
        platform.AddGovernment("irs");
        return platform;
    }

    HealthCareCoverageApproval Approval(bool highDeductible)
    {
        HealthCareCoverageApproval approval = ScriptableObject.CreateInstance<HealthCareCoverageApproval>();
        _owned.Add(approval);
        approval.highDeductible = highDeductible;
        approval.coversHealth = true;
        return approval;
    }

    static PayrollEmployee Person()
    {
        return new PayrollEmployee
        {
            gross = 1000f,
            employerHealth = 0f,
            employeeHealth = 0f,
            employerDental = 0f,
            employeeDental = 0f,
            tax = new EmployeeTaxForm()
        };
    }

    T Own<T>(T obj) where T : Object
    {
        _owned.Add(obj);
        return obj;
    }

    static int CountTag(NarrativeCalendarAsset calendar, string tag)
    {
        int count = 0;
        for (int i = 0; i < calendar.events.Count; i++)
        {
            NarrativeCalendarEvent evt = calendar.events[i];
            if (evt?.tags != null && evt.tags.Contains(tag) && !evt.tags.Contains("payroll-remit") && !evt.tags.Contains("payroll-perk"))
                count++;
            else if (tag != "payroll" && evt?.tags != null && evt.tags.Contains(tag))
                count++;
        }
        return count;
    }
}
