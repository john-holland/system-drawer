using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Firehouse dispatch biorhythm — shift cron, truck readiness, water reserve, station siren.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Civil/Firehouse Bio Rhythm")]
public sealed class FirehouseBioRhythm : DispatchBioRhythm
{
    [CronExpr] public string shiftCron = "* 7-19 * * 1-5";
    [Range(0f, 1f)] public float truckReadiness01 = 1f;
    [Range(0f, 5000f)] public float waterReserveLiters = 2000f;
    public bool stationSirenOn;
    public RestaurantVenueRuntime kitchenVenue;
    public List<string> homePersonaKeys = new List<string>();
    [CronExpr] public string mealCron = "0 12 * * *";
    public float mealDurationSeconds = 1800f;
    public List<FireFighterCard> firefighters = new List<FireFighterCard>();
    public bool alarmSounded;

    protected override void Awake()
    {
        base.Awake();
        serviceId = "fire_department";
        CentralDispatchHub.Instance?.Subscribe(serviceId, this);
        governmentAssigned = true;
        if (kitchenVenue == null)
            kitchenVenue = GetComponentInChildren<RestaurantVenueRuntime>();
        if (company != null && company.staff.Count == 0 && staff.Count > 0)
            company.staff.AddRange(staff);
    }

    public override void Tick(DateTime utcNow, float dt)
    {
        hoursCron = shiftCron;
        base.Tick(utcNow, dt);
        bool onShift = CronDue.IsActiveSchedule(shiftCron, utcNow);
        unitsAvailable01 = onShift ? truckReadiness01 : truckReadiness01 * 0.35f;
        if (!onShift && alert01 > 0.4f)
            unitsAvailable01 = Mathf.Max(unitsAvailable01, 0.55f); // call-in boost
        waterReserveLiters = Mathf.Max(0f, waterReserveLiters);
        ScheduleMeals(utcNow);
    }

    public void ScheduleMeals(DateTime utcNow)
    {
        bool mealOpen = CronDue.IsActiveSchedule(mealCron, utcNow);
        if (kitchenVenue == null)
            kitchenVenue = GetComponentInChildren<RestaurantVenueRuntime>();
        for (int i = 0; i < firefighters.Count; i++)
        {
            FireFighterCard duty = firefighters[i];
            if (duty == null)
                continue;
            duty.onShift = CronDue.IsActiveSchedule(shiftCron, utcNow) || duty.onShift;
            if (duty.arrangement == FireFighterArrangement.Responding || duty.arrangement == FireFighterArrangement.OnFire)
                continue;
            if (mealOpen && duty.onShift && duty.arrangement != FireFighterArrangement.Drunk)
            {
                duty.arrangement = FireFighterArrangement.Eating;
                duty.mealWindowId = mealCron;
                duty.mealStartSeconds = (float)utcNow.TimeOfDay.TotalSeconds;
                duty.mealEndSeconds = duty.mealStartSeconds + mealDurationSeconds;
            }
            else if (!mealOpen && duty.arrangement == FireFighterArrangement.Eating)
            {
                duty.arrangement = FireFighterArrangement.Idle;
            }
        }
    }

    public FireFighterCard FindFirefighter(string personaKey)
    {
        if (string.IsNullOrEmpty(personaKey))
            return null;
        for (int i = 0; i < firefighters.Count; i++)
        {
            if (firefighters[i] != null && string.Equals(firefighters[i].personaKey, personaKey, StringComparison.OrdinalIgnoreCase))
                return firefighters[i];
        }
        return null;
    }

    public FiremanDispatcherCallinRequestCard CallIn(string personaKey, string telecomId = null)
    {
        alarmSounded = true;
        FireFighterCard duty = FindFirefighter(personaKey);
        if (duty == null)
        {
            duty = FireFighterCard.Generate(personaKey);
            firefighters.Add(duty);
        }
        return FiremanDispatcherCallinRequestCard.GenerateFromDuty(duty, mealCron, telecomId);
    }

    public bool CanReleaseTruck(float requiredLiters) =>
        unitsAvailable01 > 0.2f && waterReserveLiters + 500f >= requiredLiters;

    public void ConsumeWater(float liters) =>
        waterReserveLiters = Mathf.Max(0f, waterReserveLiters - Mathf.Max(0f, liters));

    public void SetStationSiren(bool on) => stationSirenOn = on;
}
