using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public sealed class CharityHrServicesTests
{
    readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();

    T Own<T>(T obj) where T : UnityEngine.Object
    {
        _owned.Add(obj);
        return obj;
    }

    GameObject Go(string name) => Own(new GameObject(name));

    [TearDown]
    public void TearDown()
    {
        for (int i = _owned.Count - 1; i >= 0; i--)
        {
            if (_owned[i] != null)
                UnityEngine.Object.DestroyImmediate(_owned[i]);
        }
        _owned.Clear();
    }

    [Test]
    public void CohortSelector_RanksDriverPrompt_AndMergesOutOfRange()
    {
        var extra = new List<RetinueCohortCandidate>
        {
            Candidate("driver-a", "driver", "Drivers with level headed demeanors, desiring income, with clean cars seating more than 4.", Vector3.zero),
            Candidate("baker-a", "baker", "night baker with flour", Vector3.zero),
            Candidate("driver-far", "driver", "Drivers with level headed demeanors, desiring income, with clean cars seating more than 4.", new Vector3(200f, 0f, 0f))
        };
        var query = new RetinueCohortQuery
        {
            prompt = "Drivers with level headed demeanors, desiring income, with clean cars seating more than 4.",
            origin = Vector3.zero,
            searchRadius = 80f,
            includeOutOfRange = false,
            seed = 3,
            mergeGradient = AnimationCurve.Linear(0f, 1f, 1f, 0.5f)
        };
        var ranked = RetinueCohortSelector.Collect(query, extra);
        Assert.Greater(ranked.Count, 1);
        Assert.AreEqual("driver-a", ranked[0].personaKey);
        bool sawFar = false;
        for (int i = 0; i < ranked.Count; i++)
        {
            if (ranked[i].personaKey == "driver-far")
                sawFar = true;
        }
        Assert.IsFalse(sawFar && ranked.Find(c => c.personaKey == "driver-far").promptRank > ranked[0].promptRank);

        query.includeOutOfRange = true;
        var merged = RetinueCohortSelector.Collect(query, extra);
        RetinueCohortCandidate far = merged.Find(c => c.personaKey == "driver-far");
        Assert.IsNotNull(far);
        Assert.IsFalse(far.inRange);
        Assert.Greater(far.promptRank, float.NegativeInfinity);
        var picked = RetinueCohortSelector.Select(query, 2, extra);
        Assert.Greater(picked.Count, 0);
    }

    [Test]
    public void CompanyStaffingPrompt_FillsStaff()
    {
        var go = Go("fleet");
        var company = go.AddComponent<CompanyRegistration>();
        company.companyId = "fleet";
        company.staffingPrompt = "Drivers with level headed demeanors, desiring income, with clean cars seating more than 4.";
        var extra = new List<RetinueCohortCandidate>
        {
            Candidate("driver-a", "driver", company.staffingPrompt, Vector3.zero),
            Candidate("driver-b", "driver", company.staffingPrompt, new Vector3(4f, 0f, 0f))
        };
        int hired = RetinueCohortSelector.FillCompany(company, company.staffingPrompt, 2, extra);
        Assert.Greater(hired, 0);
        Assert.Greater(company.staff.Count, 0);
        Assert.IsNotNull(company.FindStaff("driver-a") ?? company.FindStaff("driver-b"));
    }

    [Test]
    public void PayModes_ComputeHourChoreSalary_AndDonationBalances()
    {
        var hour = new PayrollEmployee { payMode = PayMode.PerHour, hourlyRate = 20f, hoursThisPeriod = 3f, employerHealth = 0f, employeeHealth = 0f, employerDental = 0f, employeeDental = 0f };
        var chore = new PayrollEmployee { payMode = PayMode.PerChore, choreRate = 15f, choresThisPeriod = 2f };
        var salary = new PayrollEmployee { payMode = PayMode.Salary, gross = 900f };
        Assert.AreEqual(60f, hour.PeriodGross(), 0.01f);
        Assert.AreEqual(30f, chore.PeriodGross(), 0.01f);
        Assert.AreEqual(900f, salary.PeriodGross(), 0.01f);

        var book = Go("books").AddComponent<PayrollBook>();
        book.openingCash = 1000f;
        Assert.IsTrue(book.PostDonation(50f, true, 1f, out _));
        Assert.AreEqual(1050f, book.Cash, 0.01f);
        Assert.AreEqual(50f, book.Get(PayrollAccount.DonationIncome), 0.01f);
        Assert.IsTrue(book.PostCharitableAsset(25f, true, 2f, out _));
        Assert.AreEqual(25f, book.Get(PayrollAccount.CharitableAsset), 0.01f);
        Assert.IsTrue(book.Post(new[] { hour }, 3f, 26, null, out _));
        Assert.AreEqual(60f, book.Get(PayrollAccount.WagesExpense), 0.01f);
    }

    [Test]
    public void ServiceDispatcher_EmitsPaidTaskAndConversationPrebake()
    {
        var go = Go("svc");
        var company = go.AddComponent<CompanyRegistration>();
        company.TryHire("driver-a", "driver", 10);
        go.AddComponent<PayrollBook>();
        var catalog = go.AddComponent<DemocratizedApplicationServiceCatalog>();
        catalog.EnsureDefaults();
        var dispatcher = go.AddComponent<DemocratizedApplicationServiceDispatcher>();
        dispatcher.company = company;
        dispatcher.catalog = catalog;
        dispatcher.payroll = go.GetComponent<PayrollBook>();
        dispatcher.conversation = go.AddComponent<ConversationTravelAgent>();
        var task = dispatcher.Dispatch("chore", new Vector3(2f, 0f, 0f));
        Assert.IsNotNull(task);
        Assert.AreEqual(PayMode.PerChore, task.payMode);
        Assert.Greater(task.cards.Count, 0);
        Assert.Greater(task.conversationSteps.Count, 0);
        Assert.IsTrue(dispatcher.Complete(task, 0f, 1f, 1f));
    }

    [Test]
    public void CharityPrompt_SetsHours_SelectsStudents_CapsTelecom()
    {
        var go = Go("egg");
        var charity = go.AddComponent<CharityCompany>();
        charity.Ensure();
        var extra = new List<RetinueCohortCandidate>
        {
            Candidate("student-a", "student", "staff from local students", Vector3.zero),
            Candidate("student-b", "student", "staff from local students", new Vector3(3f, 0f, 0f))
        };
        var bio = go.AddComponent<CharityBioRhythm>();
        bio.charity = charity;
        charity.company.staff.Clear();
        RetinueCohortSelector.FillCompany(charity.company, "staff from local students", 2, extra);
        bio.ApplyPrompt("the Egg charity called from 10 am to 4 pm everyday, with staff from local students");
        Assert.AreEqual(10, bio.openHour);
        Assert.AreEqual(16, bio.closeHour);
        Assert.IsTrue(bio.hoursCron.Contains("10-16"));
        Assert.Greater(bio.associatedActors.Count, 0);
        var filtered = bio.FilterSg4dConsumption(new List<string> { bio.associatedActors[0], "outsider" }, new DateTime(2026, 12, 29, 11, 0, 0, DateTimeKind.Utc));
        Assert.IsTrue(filtered.Contains(bio.associatedActors[0]));
        Assert.IsFalse(filtered.Contains("outsider"));

        var travel = go.AddComponent<CharityTravelAgent>();
        travel.charity = charity;
        travel.contactAttemptLimit = 3;
        Assert.IsTrue(travel.TryTelecomContact("client-1"));
        Assert.IsTrue(travel.TryTelecomContact("client-1"));
        Assert.IsTrue(travel.TryTelecomContact("client-1"));
        Assert.IsFalse(travel.TryTelecomContact("client-1"));
    }

    [Test]
    public void HrHire_WritesEmployeeAssetDaoAndDto()
    {
        var go = Go("hr");
        var office = go.AddComponent<HumanResourcesOfficeCompany>();
        office.Ensure();
        var employer = Go("parent").AddComponent<CompanyRegistration>();
        employer.companyId = "parent_co";
        office.parentCompany = employer;
        var dao = go.AddComponent<StatisticalRetinueDao>();
        var payroll = go.AddComponent<PayrollBook>();
        var hiring = go.AddComponent<HiringTravelAgent>();
        hiring.office = office;
        hiring.dao = dao;
        hiring.payroll = payroll;
        hiring.warden = go.AddComponent<CareerWarden>();
        var doll = Own(ScriptableObject.CreateInstance<CivilianPaperDoll>());
        doll.personaKey = "hire-a";
        var role = Own(ScriptableObject.CreateInstance<CareerRoleSpec>());
        role.roleId = "clerk";
        role.peckingOrder = 18;
        EmployeeAsset asset = hiring.HireCandidate(doll, role, employer);
        Own(asset);
        Assert.IsNotNull(asset);
        Assert.AreEqual("hire-a", asset.personaKey);
        Assert.AreEqual("parent_co", asset.companyId);
        Assert.IsTrue(dao.TryGetIndividual("hr.employee", SpecificityKey.Persona("hire-a"), out var row));
        Assert.AreEqual("clerk", row.role);
        string json = EmployeeContinuuuumClient.DtoJson(asset);
        Assert.IsTrue(json.Contains("hire-a"));
        Assert.IsTrue(json.Contains("parent_co"));
        Assert.Greater(payroll.employees.Count, 0);
        hiring.Prebake();
        Assert.Greater(hiring.prebakedSteps.Count, 0);
    }

    [Test]
    public void Lattice_MapsCharityAndHrOffice()
    {
        Assert.AreEqual(CivilSystemKind.Charity, CivilSystemLattice.KindFromBuildingType("charity"));
        Assert.AreEqual(CivilSystemKind.Charity, CivilSystemLattice.KindFromBuildingType("nonprofit"));
        Assert.AreEqual(CivilSystemKind.Charity, CivilSystemLattice.KindFromBuildingType("aarp"));
        Assert.AreEqual(CivilSystemKind.Charity, CivilSystemLattice.KindFromBuildingType("foundation"));
        Assert.AreEqual(CivilSystemKind.HumanResourcesOffice, CivilSystemLattice.KindFromBuildingType("hr"));
        Assert.AreEqual(CivilSystemKind.HumanResourcesOffice, CivilSystemLattice.KindFromBuildingType("hr_office"));
        Assert.AreEqual(CivilSystemKind.HumanResourcesOffice, CivilSystemLattice.KindFromBuildingType("human_resources"));
        Assert.AreEqual(CivilSystemKind.PrivateIndustry, CivilSystemLattice.KindFromBuildingType("sales_office"));
    }

    static RetinueCohortCandidate Candidate(string key, string role, string sentence, Vector3 world)
    {
        return new RetinueCohortCandidate
        {
            retinueId = key,
            personaKey = key,
            role = role,
            sentence = sentence,
            world = world,
            included = true,
            peckingOrder = 20
        };
    }
}
