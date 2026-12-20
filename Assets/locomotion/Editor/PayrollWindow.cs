using System.Collections.Generic;
using Locomotion.Narrative;
using UnityEditor;
using UnityEngine;

public sealed class PayrollWindow : EditorWindow
{
    PayrollBook _book;
    PayrollSchedule _schedule;
    NarrativeCalendarAsset _calendar;
    Vector2 _scroll;

    [MenuItem("Window/System Drawer/Payroll")]
    public static void Open()
    {
        GetWindow<PayrollWindow>("Payroll");
    }

    void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        _book = (PayrollBook)EditorGUILayout.ObjectField("Book", _book, typeof(PayrollBook), true);
        _schedule = (PayrollSchedule)EditorGUILayout.ObjectField("Schedule", _schedule, typeof(PayrollSchedule), true);
        _calendar = (NarrativeCalendarAsset)EditorGUILayout.ObjectField("Calendar", _calendar, typeof(NarrativeCalendarAsset), true);
        if (_book != null)
        {
            _book.openingCash = EditorGUILayout.FloatField("Opening cash", _book.openingCash);
            if (_book.safeguards == null)
                _book.safeguards = new PayrollSafeguards();
            _book.safeguards.safeguardsEnabled = EditorGUILayout.Toggle("Safeguards", _book.safeguards.safeguardsEnabled);
            _book.safeguards.refuseNegativeNet = EditorGUILayout.Toggle("Refuse negative net", _book.safeguards.refuseNegativeNet);
            _book.safeguards.requireCashCover = EditorGUILayout.Toggle("Require cash cover", _book.safeguards.requireCashCover);
            DrawEmployees();
        }
        if (_schedule != null && GUILayout.Button("Arm schedule"))
        {
            if (_calendar != null)
                _schedule.calendar = _calendar;
            if (_book != null)
                _schedule.book = _book;
            _schedule.Arm(null);
        }
        EditorGUILayout.EndScrollView();
    }

    void DrawEmployees()
    {
        if (_book.employees == null)
            _book.employees = new List<PayrollEmployee>();
        if (GUILayout.Button("Add employee"))
            _book.employees.Add(new PayrollEmployee());
        for (int i = 0; i < _book.employees.Count; i++)
        {
            PayrollEmployee person = _book.employees[i];
            if (person == null)
                continue;
            person.personaKey = EditorGUILayout.TextField("Persona", person.personaKey);
            person.gross = EditorGUILayout.FloatField("Gross", person.gross);
            person.tier = (CoverageTier)EditorGUILayout.EnumPopup("Tier", person.tier);
            person.employerHealth = EditorGUILayout.FloatField("Employer health", person.employerHealth);
            person.employeeHealth = EditorGUILayout.FloatField("Employee health", person.employeeHealth);
            person.employerDental = EditorGUILayout.FloatField("Employer dental", person.employerDental);
            person.employeeDental = EditorGUILayout.FloatField("Employee dental", person.employeeDental);
            person.traditionalRate = EditorGUILayout.Slider("Traditional", person.traditionalRate, 0f, 1f);
            person.rothRate = EditorGUILayout.Slider("Roth", person.rothRate, 0f, 1f);
            person.hsaEmployeeRate = EditorGUILayout.Slider("HSA employee", person.hsaEmployeeRate, 0f, 1f);
            person.fsaEmployeeRate = EditorGUILayout.Slider("FSA employee", person.fsaEmployeeRate, 0f, 1f);
            person.hsaEmployerRate = EditorGUILayout.Slider("HSA employer", person.hsaEmployerRate, 0f, 1f);
            person.fsaEmployerRate = EditorGUILayout.Slider("FSA employer", person.fsaEmployerRate, 0f, 1f);
            person.nonelectiveRate = EditorGUILayout.Slider("Nonelective", person.nonelectiveRate, 0f, 1f);
            person.matchOn = EditorGUILayout.Toggle("Match", person.matchOn);
            person.employerContributionsRoth = EditorGUILayout.Toggle("Employer Roth", person.employerContributionsRoth);
            person.approval = (HealthCareCoverageApproval)EditorGUILayout.ObjectField("Approval", person.approval, typeof(HealthCareCoverageApproval), false);
            if (person.tax == null)
                person.tax = new EmployeeTaxForm();
            person.tax.filingStatus = (FilingStatus)EditorGUILayout.EnumPopup("Filing", person.tax.filingStatus);
            person.tax.dependentCount = EditorGUILayout.IntField("Dependents", person.tax.dependentCount);
            person.tax.extraRate = EditorGUILayout.FloatField("Extra withholding", person.tax.extraRate);
            if (person.perks == null)
                person.perks = new List<PerkInpaint>();
            if (GUILayout.Button("Add perk"))
                person.perks.Add(new PerkInpaint());
            for (int p = 0; p < person.perks.Count; p++)
            {
                PerkInpaint perk = person.perks[p];
                if (perk == null)
                    continue;
                perk.perkId = EditorGUILayout.TextField("Perk", perk.perkId);
                perk.inpaintPrompt = EditorGUILayout.TextField("Prompt", perk.inpaintPrompt);
                perk.hasInpaint = EditorGUILayout.Toggle("Inpaint", perk.hasInpaint);
                perk.employerAmount = EditorGUILayout.FloatField("Employer amount", perk.employerAmount);
                perk.employeeAmount = EditorGUILayout.FloatField("Employee amount", perk.employeeAmount);
                perk.deferToRemit = EditorGUILayout.Toggle("Defer", perk.deferToRemit);
                perk.eventType = (PerkEventType)EditorGUILayout.EnumPopup("Event", perk.eventType);
            }
        }
    }
}
