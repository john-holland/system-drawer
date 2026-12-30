using UnityEngine;

/// <summary>Charity building: stations, donation desk, optional kitchen from parent company food.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Charity Building Ragdoll")]
public sealed class CharityBuildingRagdoll : BuildingRagdoll
{
    public CharityCompany charityCompany;
    public CharityBioRhythm bioRhythm;
    public CivilVenueAmenities amenities;
    public Transform donationDesk;
    public Transform callStation;
    public Transform kitchen;
    public bool nestedTenant;

    protected override void Awake()
    {
        base.Awake();
        if (charityCompany == null)
            charityCompany = GetComponent<CharityCompany>() ?? gameObject.AddComponent<CharityCompany>();
        charityCompany.Ensure();
        if (bioRhythm == null)
            bioRhythm = GetComponent<CharityBioRhythm>() ?? gameObject.AddComponent<CharityBioRhythm>();
        if (amenities == null)
            amenities = GetComponent<CivilVenueAmenities>() ?? gameObject.AddComponent<CivilVenueAmenities>();
        amenities.company = charityCompany.company;
        if (staff.Count == 0 && charityCompany.company != null)
            staff.AddRange(charityCompany.company.staff);
        if (restaurantSpaces.Count == 0 && amenities.kitchenVenue != null)
            restaurantSpaces.Add(amenities.kitchenVenue);
        if (kitchen == null && amenities.kitchenVenue != null)
            kitchen = amenities.kitchenVenue.transform;
        if (nestedTenant)
        {
            var parent = GetComponentInParent<BuildingRagdoll>();
            if (parent != null && parent != this && parent.restaurantSpaces.Count > 0 && restaurantSpaces.Count == 0)
                restaurantSpaces.AddRange(parent.restaurantSpaces);
        }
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
