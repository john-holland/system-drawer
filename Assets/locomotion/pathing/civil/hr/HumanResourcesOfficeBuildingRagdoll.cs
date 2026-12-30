using UnityEngine;

/// <summary>HR building: interview, records, optional kitchen from parent restaurant spaces.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Human Resources Office Building Ragdoll")]
public sealed class HumanResourcesOfficeBuildingRagdoll : BuildingRagdoll
{
    public HumanResourcesOfficeCompany officeCompany;
    public CivilVenueAmenities amenities;
    public Transform interviewRoom;
    public Transform recordsDesk;
    public Transform kitchen;
    public HiringTravelAgent hiring;

    protected override void Awake()
    {
        base.Awake();
        if (officeCompany == null)
            officeCompany = GetComponent<HumanResourcesOfficeCompany>() ?? gameObject.AddComponent<HumanResourcesOfficeCompany>();
        officeCompany.Ensure();
        if (amenities == null)
            amenities = GetComponent<CivilVenueAmenities>() ?? gameObject.AddComponent<CivilVenueAmenities>();
        amenities.company = officeCompany.company;
        if (hiring == null)
            hiring = GetComponent<HiringTravelAgent>() ?? gameObject.AddComponent<HiringTravelAgent>();
        if (staff.Count == 0 && officeCompany.company != null)
            staff.AddRange(officeCompany.company.staff);
        BuildingRagdoll parent = officeCompany.parentCompany != null
            ? officeCompany.parentCompany.GetComponent<BuildingRagdoll>()
            : GetComponentInParent<BuildingRagdoll>();
        if (parent != null && parent != this && officeCompany.subcontractFoodFromParent)
        {
            if (restaurantSpaces.Count == 0 && parent.restaurantSpaces.Count > 0)
                restaurantSpaces.AddRange(parent.restaurantSpaces);
            if (kitchen == null && restaurantSpaces.Count > 0 && restaurantSpaces[0] != null)
                kitchen = restaurantSpaces[0].transform;
        }
        if (restaurantSpaces.Count == 0 && amenities.kitchenVenue != null)
            restaurantSpaces.Add(amenities.kitchenVenue);
    }
}
