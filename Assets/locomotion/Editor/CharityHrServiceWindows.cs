using UnityEditor;
using UnityEngine;

public sealed class HumanResourcesOfficeWindow : EditorWindow
{
    HumanResourcesOfficeCompany _office;
    HiringTravelAgent _hiring;
    EmployeeAsset _employee;

    [MenuItem("Locomotion/Human Resources Office")]
    public static void Open()
    {
        GetWindow<HumanResourcesOfficeWindow>("HR Office").minSize = new Vector2(420, 360);
    }

    void OnEnable() => CityPixelGridDesignerUndo.BindRepaint(this, Repaint);
    void OnDisable() => CityPixelGridDesignerUndo.UnbindRepaint(Repaint);

    void OnGUI()
    {
        CityPixelGridDesignerUndo.DrawToolbar();
        _office = (HumanResourcesOfficeCompany)EditorGUILayout.ObjectField("Office", _office, typeof(HumanResourcesOfficeCompany), true);
        _hiring = (HiringTravelAgent)EditorGUILayout.ObjectField("Hiring", _hiring, typeof(HiringTravelAgent), true);
        _employee = (EmployeeAsset)EditorGUILayout.ObjectField("Employee", _employee, typeof(EmployeeAsset), false);
        if (_office != null && GUILayout.Button("Ensure office"))
        {
            CityPixelGridDesignerUndo.Record(_office, "Ensure HR Office");
            _office.Ensure();
        }
        if (_hiring != null && GUILayout.Button("Prebake hiring"))
            _hiring.Prebake();
        if (_employee != null)
            EditorGUILayout.HelpBox(_employee.personaKey + " @ " + _employee.companyId, MessageType.Info);
    }
}

public sealed class CharityWindow : EditorWindow
{
    CharityCompany _charity;
    CharityBioRhythm _bio;
    string _prompt = "the Egg charity called from 10 am to 4 pm everyday, with staff from local students";

    [MenuItem("Locomotion/Charity")]
    public static void Open()
    {
        GetWindow<CharityWindow>("Charity").minSize = new Vector2(420, 320);
    }

    void OnEnable() => CityPixelGridDesignerUndo.BindRepaint(this, Repaint);
    void OnDisable() => CityPixelGridDesignerUndo.UnbindRepaint(Repaint);

    void OnGUI()
    {
        CityPixelGridDesignerUndo.DrawToolbar();
        _charity = (CharityCompany)EditorGUILayout.ObjectField("Charity", _charity, typeof(CharityCompany), true);
        _bio = (CharityBioRhythm)EditorGUILayout.ObjectField("BioRhythm", _bio, typeof(CharityBioRhythm), true);
        _prompt = EditorGUILayout.TextField("Prompt", _prompt);
        if (_bio != null && GUILayout.Button("Apply prompt"))
        {
            CityPixelGridDesignerUndo.Record(_bio, "Apply Charity Prompt");
            _bio.ApplyPrompt(_prompt);
        }
        if (_charity != null && GUILayout.Button("Receive donation 100"))
            _charity.ReceiveDonation(100f, 0f);
    }
}

public sealed class DemocratizedServiceWindow : EditorWindow
{
    DemocratizedApplicationServiceDispatcher _dispatcher;
    string _service = "chore";

    [MenuItem("Locomotion/Democratized Service")]
    public static void Open()
    {
        GetWindow<DemocratizedServiceWindow>("Democratized Service").minSize = new Vector2(400, 280);
    }

    void OnEnable() => CityPixelGridDesignerUndo.BindRepaint(this, Repaint);
    void OnDisable() => CityPixelGridDesignerUndo.UnbindRepaint(Repaint);

    void OnGUI()
    {
        CityPixelGridDesignerUndo.DrawToolbar();
        _dispatcher = (DemocratizedApplicationServiceDispatcher)EditorGUILayout.ObjectField("Dispatcher", _dispatcher, typeof(DemocratizedApplicationServiceDispatcher), true);
        _service = EditorGUILayout.TextField("Service", _service);
        if (_dispatcher != null && GUILayout.Button("Dispatch"))
            _dispatcher.Dispatch(_service, _dispatcher.transform.position);
    }
}

public sealed class EmployeeWizard : EditorWindow
{
    EmployeeAsset _asset;
    CompanyRegistration _company;
    CareerWarden _warden;
    CivilianPaperDoll _doll;
    HiringTravelAgent _hiring;

    [MenuItem("Locomotion/Employee Wizard")]
    public static void Open()
    {
        GetWindow<EmployeeWizard>("Employee Wizard").minSize = new Vector2(440, 420);
    }

    void OnEnable()
    {
        if (_asset == null)
            _asset = CreateInstance<EmployeeAsset>();
        CityPixelGridDesignerUndo.BindRepaint(this, Repaint);
    }

    void OnDisable() => CityPixelGridDesignerUndo.UnbindRepaint(Repaint);

    void OnGUI()
    {
        CityPixelGridDesignerUndo.DrawToolbar();
        _asset.personaKey = CityPixelGridDesignerUndo.Draw(_asset, "Employee Persona", _asset.personaKey,
            v => EditorGUILayout.TextField("Persona", v));
        _asset.hiringManagerKey = CityPixelGridDesignerUndo.Draw(_asset, "Hiring Manager", _asset.hiringManagerKey,
            v => EditorGUILayout.TextField("Hiring manager", v));
        _asset.hrOfficeId = CityPixelGridDesignerUndo.Draw(_asset, "HR Office", _asset.hrOfficeId,
            v => EditorGUILayout.TextField("HR office", v));
        _asset.companyId = CityPixelGridDesignerUndo.Draw(_asset, "Company Id", _asset.companyId,
            v => EditorGUILayout.TextField("Company", v));
        _asset.peckingOrder = CityPixelGridDesignerUndo.Draw(_asset, "Pecking", _asset.peckingOrder,
            v => EditorGUILayout.IntField("Pecking", v));
        _asset.scheduleCron = CityPixelGridDesignerUndo.Draw(_asset, "Schedule", _asset.scheduleCron,
            v => EditorGUILayout.TextField("Schedule cron", v));
        _asset.healthCoverage = (HealthCareCoverageApproval)EditorGUILayout.ObjectField("Health", _asset.healthCoverage, typeof(HealthCareCoverageApproval), false);
        _asset.dentalCoverage = (HealthCareCoverageApproval)EditorGUILayout.ObjectField("Dental", _asset.dentalCoverage, typeof(HealthCareCoverageApproval), false);
        _asset.job = (CareerRoleSpec)EditorGUILayout.ObjectField("Job", _asset.job, typeof(CareerRoleSpec), false);
        _company = (CompanyRegistration)EditorGUILayout.ObjectField("Employer", _company, typeof(CompanyRegistration), true);
        _warden = (CareerWarden)EditorGUILayout.ObjectField("Career warden", _warden, typeof(CareerWarden), true);
        _doll = (CivilianPaperDoll)EditorGUILayout.ObjectField("Candidate", _doll, typeof(CivilianPaperDoll), false);
        _hiring = (HiringTravelAgent)EditorGUILayout.ObjectField("Hiring agent", _hiring, typeof(HiringTravelAgent), true);

        if (GUILayout.Button("Write Employee Asset"))
        {
            string path = EditorUtility.SaveFilePanelInProject("Employee Asset", _asset.personaKey, "asset", "Save employee");
            if (!string.IsNullOrEmpty(path))
            {
                var copy = Instantiate(_asset);
                AssetDatabase.CreateAsset(copy, path);
                AssetDatabase.SaveAssets();
            }
        }
        if (GUILayout.Button("Hire into company") && _company != null)
        {
            CityPixelGridDesignerUndo.Record(_company, "Hire Employee");
            if (_hiring != null && _doll != null)
                _hiring.HireCandidate(_doll, _asset.job, _company);
            else
                _company.TryHire(_asset.personaKey, _asset.job != null ? _asset.job.roleId : "staff", _asset.peckingOrder);
        }
        if (GUILayout.Button("Sync Continuuuum") && _asset != null)
            EmployeeContinuuuumClient.Put(_asset);
    }
}
