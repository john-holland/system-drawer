using System.Collections.Generic;
using Locomotion.Narrative;
using UnityEngine;

[AddComponentMenu("Locomotion/Civil/Payroll Bio Rhythm")]
public sealed class PayrollBioRhythm : MonoBehaviour
{
    public PayrollBook book;
    public PayrollSchedule schedule;
    public NarrativeScheduler scheduler;
    public CentralMonitaryIndex index;
    public EconomicReviewPlatform platform;
    public float periodSeconds = 14f * 86400f;
    public float anchorSeconds;
    [Range(0f, 1f)] public float phase01;
    [Range(0f, 1f)] public float strain01;
    public float lastSeconds;

    public void Notify(float narrativeSeconds)
    {
        if (narrativeSeconds + 1e-3f < lastSeconds)
            Rewind(narrativeSeconds);
        lastSeconds = narrativeSeconds;
        if (periodSeconds > 1f)
        {
            float into = narrativeSeconds - anchorSeconds;
            phase01 = Mathf.Repeat(into / periodSeconds, 1f);
        }
        if (book != null)
            strain01 = book.lastCashOut / Mathf.Max(1f, book.lastCashBefore);
    }

    public void Rewind(float narrativeSeconds)
    {
        if (book != null)
            book.RestoreTo(narrativeSeconds);
        if (index != null)
            index.RestoreTo(narrativeSeconds);
        if (platform != null)
            platform.RestoreSubmissions(narrativeSeconds);
        if (scheduler != null)
            scheduler.ClearTriggeredAfter(NarrativeDateTime.FromDateTimeUtc(
                System.DateTime.UnixEpoch.AddSeconds(narrativeSeconds)));
        bool prune = book == null || book.safeguards == null || book.safeguards.On(book.safeguards.pruneHiddenCards);
        HospitalHealthCareCard[] hospital = FindObjectsByType<HospitalHealthCareCard>(FindObjectsSortMode.None);
        for (int i = 0; i < hospital.Length; i++)
            hospital[i].Refresh(narrativeSeconds, prune);
        DentalCareCard[] dental = FindObjectsByType<DentalCareCard>(FindObjectsSortMode.None);
        for (int i = 0; i < dental.Length; i++)
            dental[i].Refresh(narrativeSeconds, prune);
    }
}
