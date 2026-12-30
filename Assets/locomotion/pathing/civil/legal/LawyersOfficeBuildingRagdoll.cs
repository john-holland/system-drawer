using UnityEngine;

/// <summary>Law office building: nested tenant or standalone, with optional kitchen and meeting room.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Lawyers Office Building Ragdoll")]
public sealed class LawyersOfficeBuildingRagdoll : BuildingRagdoll
{
    public LawyerOfficeCompany officeCompany;
    public LawOffice office;
    public LawyerBioRhythm bioRhythm;
    public CivilVenueAmenities amenities;
    public Transform lawyerDesk;
    public Transform paralegalDesk;
    public Transform meetingRoom;
    public Transform bathroom;
    public Transform officeChair;
    public bool nestedTenant;

    protected override void Awake()
    {
        base.Awake();
        if (officeCompany == null)
            officeCompany = GetComponent<LawyerOfficeCompany>() ?? gameObject.AddComponent<LawyerOfficeCompany>();
        officeCompany.Ensure();
        if (office == null)
            office = GetComponent<LawOffice>() ?? gameObject.AddComponent<LawOffice>();
        if (bioRhythm == null)
            bioRhythm = GetComponent<LawyerBioRhythm>() ?? gameObject.AddComponent<LawyerBioRhythm>();
        office.bio = bioRhythm;
        if (amenities == null)
            amenities = GetComponent<CivilVenueAmenities>() ?? gameObject.AddComponent<CivilVenueAmenities>();
        amenities.company = officeCompany.company;
        if (staff.Count == 0 && officeCompany.company != null)
            staff.AddRange(officeCompany.company.staff);
        if (restaurantSpaces.Count == 0 && amenities.kitchenVenue != null)
            restaurantSpaces.Add(amenities.kitchenVenue);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        bioRhythm?.Tick(System.DateTime.UtcNow);
    }

    public void SetOpen(bool open)
    {
        if (open) amenities?.OnVenueOpen();
        else amenities?.OnVenueClose();
    }
}
