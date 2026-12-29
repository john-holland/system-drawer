using System;

/// <summary>Default executive pecking catalog for companies that opt in.</summary>
public static class CompanyExecutiveRoles
{
    public static readonly string[] Roles =
    {
        "ceo", "coo", "cto", "director_of_hr", "office_manager", "hiring_manager"
    };

    public static readonly int[] Pecking = { 1, 2, 3, 4, 6, 8 };

    public static int PeckingFor(string role)
    {
        if (string.IsNullOrEmpty(role))
            return 20;
        for (int i = 0; i < Roles.Length; i++)
        {
            if (string.Equals(Roles[i], role, StringComparison.OrdinalIgnoreCase)
                || string.Equals(Roles[i].Replace("_", ""), role.Replace("_", "").Replace(" ", ""), StringComparison.OrdinalIgnoreCase))
                return Pecking[i];
        }
        if (string.Equals(role, "DirectorOfHr", StringComparison.OrdinalIgnoreCase)
            || string.Equals(role, "director of hr", StringComparison.OrdinalIgnoreCase))
            return 4;
        if (string.Equals(role, "OfficeManager", StringComparison.OrdinalIgnoreCase))
            return 6;
        if (string.Equals(role, "HiringManager", StringComparison.OrdinalIgnoreCase))
            return 8;
        return 20;
    }

    public static void Ensure(CompanyRegistration company)
    {
        if (company == null)
            return;
        for (int i = 0; i < Roles.Length; i++)
        {
            if (company.FindStaff(Roles[i]) == null)
                company.TryHire(Roles[i], Roles[i], Pecking[i]);
        }
    }
}
