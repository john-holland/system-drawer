using UnityEngine;

/// <summary>Wake/sleep stub runtime for stretch institutions until full BT ships.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Institution Stub")]
public sealed class CivilInstitutionStub : MonoBehaviour
{
    public CivilSystemKind kind = CivilSystemKind.Generic;
    public string buildingTypeId;
    public string hoursCron = "* 8-20 * * *";
    public BuildingRagdoll buildingRagdoll;
    public StoreBase store;
    public bool isAwake;

    void Awake()
    {
        if (buildingRagdoll == null)
            buildingRagdoll = GetComponent<BuildingRagdoll>();
        if (store == null)
            store = GetComponent<StoreBase>();
        if (string.IsNullOrEmpty(buildingTypeId))
            buildingTypeId = kind.ToString().ToLowerInvariant();
        if (kind == CivilSystemKind.FireStation && GetComponent<FireStationBootstrap>() == null)
            gameObject.AddComponent<FireStationBootstrap>();
        else if (kind == CivilSystemKind.CarRepair && GetComponent<VehicleRepairCenterBootstrap>() == null)
            gameObject.AddComponent<VehicleRepairCenterBootstrap>();
        else if ((kind == CivilSystemKind.BusDepot || kind == CivilSystemKind.TransitHub)
                 && GetComponent<BusStationBootstrap>() == null)
            gameObject.AddComponent<BusStationBootstrap>();
        else if (kind == CivilSystemKind.Airport && GetComponent<AirportBootstrap>() == null)
            gameObject.AddComponent<AirportBootstrap>();
        else if (kind == CivilSystemKind.PoliceStation && GetComponent<PoliceStationBootstrap>() == null)
            gameObject.AddComponent<PoliceStationBootstrap>();
        else if (kind == CivilSystemKind.Prison && GetComponent<PrisonBootstrap>() == null)
            gameObject.AddComponent<PrisonBootstrap>();
        else if (kind == CivilSystemKind.School && GetComponent<SchoolBootstrap>() == null)
            gameObject.AddComponent<SchoolBootstrap>();
        else if (kind == CivilSystemKind.CourtHouse && GetComponent<LegalBuildingBootstrap>() == null)
            gameObject.AddComponent<LegalBuildingBootstrap>();
        else if (kind == CivilSystemKind.LawOffice && GetComponent<LawOfficeBootstrap>() == null)
            gameObject.AddComponent<LawOfficeBootstrap>();
        else if (kind == CivilSystemKind.Charity && GetComponent<CharityBootstrap>() == null)
            gameObject.AddComponent<CharityBootstrap>();
        else if (kind == CivilSystemKind.HumanResourcesOffice && GetComponent<HumanResourcesOfficeBootstrap>() == null)
            gameObject.AddComponent<HumanResourcesOfficeBootstrap>();
        else if ((kind == CivilSystemKind.VotingPlace || kind == CivilSystemKind.TownHall)
                 && GetComponent<VotingPlaceBootstrap>() == null)
            gameObject.AddComponent<VotingPlaceBootstrap>();
        else if (kind == CivilSystemKind.Church && GetComponent<ChurchTheocracyBootstrap>() == null)
            gameObject.AddComponent<ChurchTheocracyBootstrap>();
        else if (kind == CivilSystemKind.UnemploymentOffice && GetComponent<UnemploymentOfficeBootstrap>() == null)
            gameObject.AddComponent<UnemploymentOfficeBootstrap>();
        else if (kind == CivilSystemKind.TrainStation && GetComponent<TrainStationRuntime>() == null)
            gameObject.AddComponent<TrainStationRuntime>();
        else if (kind == CivilSystemKind.GrainSilo && GetComponent<GrainSiloStubRuntime>() == null)
            gameObject.AddComponent<GrainSiloStubRuntime>();
        else if (kind == CivilSystemKind.RailMaintenanceDepot && GetComponent<RailMaintenanceDepotStub>() == null)
            gameObject.AddComponent<RailMaintenanceDepotStub>();
        else if (kind == CivilSystemKind.GasStation && GetComponent<GasStationBootstrap>() == null)
            gameObject.AddComponent<GasStationBootstrap>();
        else if (kind == CivilSystemKind.Park && GetComponent<ParkBootstrap>() == null)
            gameObject.AddComponent<ParkBootstrap>();
        else if (kind == CivilSystemKind.SanitationFacility && GetComponent<SanitationBootstrap>() == null)
            gameObject.AddComponent<SanitationBootstrap>();
        else if (kind == CivilSystemKind.ClothingStore && GetComponent<ClothingStoreBootstrap>() == null)
            gameObject.AddComponent<ClothingStoreBootstrap>();
        else if (kind == CivilSystemKind.Factory && GetComponent<SanitationFacilityRuntime>() == null)
        {
            string typeId = (buildingTypeId ?? "").ToLowerInvariant();
            bool textile = typeId.Contains("textile") || typeId.Contains("weaving") || typeId.Contains("loom");
            if (textile && GetComponent<TextileMillBootstrap>() == null)
                gameObject.AddComponent<TextileMillBootstrap>();
            else if (!textile && GetComponent<FactoryBootstrap>() == null
                     && GetComponent<TextileMillBootstrap>() == null)
                gameObject.AddComponent<FactoryBootstrap>();
        }
        else if (IsHospitalityOrSecurityKind(kind) && GetComponent<HospitalityInstitutionBootstrap>() == null)
            gameObject.AddComponent<HospitalityInstitutionBootstrap>();
    }

    static bool IsHospitalityOrSecurityKind(CivilSystemKind k)
    {
        return k == CivilSystemKind.NightClub || k == CivilSystemKind.Bar
            || k == CivilSystemKind.Inn || k == CivilSystemKind.Hotel
            || k == CivilSystemKind.MilitaryCheckpoint || k == CivilSystemKind.SpyAgency
            || k == CivilSystemKind.Embassy || k == CivilSystemKind.GovLegislative
            || k == CivilSystemKind.Monarchic || k == CivilSystemKind.Spa
            || k == CivilSystemKind.PrivateIndustry || k == CivilSystemKind.BarberShop;
    }

    public void SetAwake(bool awake)
    {
        isAwake = awake;
        if (store != null)
            store.SetOpen(awake);
        else if (buildingRagdoll?.bio != null)
        {
            if (awake) buildingRagdoll.bio.NotifyOpen();
            else buildingRagdoll.bio.NotifyClosed();
        }
        var amenities = GetComponent<CivilVenueAmenities>();
        if (amenities != null)
        {
            if (awake) amenities.OnVenueOpen();
            else amenities.OnVenueClose();
        }
        SendMessage(awake ? "OnCivilVenueOpen" : "OnCivilVenueClose", this, SendMessageOptions.DontRequireReceiver);
    }

    public CivilVenueNode ToVenueNode(string stableId = null)
    {
        return new CivilVenueNode
        {
            stableId = string.IsNullOrEmpty(stableId) ? gameObject.name : stableId,
            kind = kind,
            buildingTypeId = buildingTypeId,
            hoursCron = hoursCron,
            contextOwner = gameObject,
            venueBio = GetComponent<CivilVenueBioRhythmService>()
        };
    }
}
