
using System;
using System.Collections;
using UnityEngine;

public enum SailSize
{
    Closed = 0,
    OneThird = 1,
    TwoThirds = 2,
    ThreeThirds = 3
}

public enum WindLevel
{
    NoWind = 0,
    LightWind = 1,
    FairWind = 2,
    StrongWind = 3,
    StormWind = 4
}

public enum SailCondition
{
    Closed,
    Loose,
    Firm,
    Strained,
    Torn
}

[Serializable]
public class SailVisualSet
{
    public GameObject loose;
    public GameObject firm;
    public GameObject strained;
    public GameObject torn;

    public void Show(SailCondition condition)
    {
        SetActive(loose, condition == SailCondition.Loose);
        SetActive(firm, condition == SailCondition.Firm);
        SetActive(strained, condition == SailCondition.Strained);
        SetActive(torn, condition == SailCondition.Torn);
    }

    private static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }
}

[Serializable]
public class SailRigSetup
{
    [Header("Transform and Visuals")]
    public Transform sailRoot;

    public SailVisualSet visuals = new SailVisualSet();

    [Header("Position Offsets By Sail Size")]
    public Vector3 closedPositionOffset;
    public Vector3 oneThirdPositionOffset;
    public Vector3 twoThirdsPositionOffset;
    public Vector3 threeThirdsPositionOffset;

    [Header("Scale Multipliers By Sail Size")]
    [Min(0.01f)] public float closedScale = 1f;
    [Min(0.01f)] public float oneThirdScale = 0.4f;
    [Min(0.01f)] public float twoThirdsScale = 0.7f;
    [Min(0.01f)] public float threeThirdsScale = 1f;

    [NonSerialized] private Vector3 originalLocalPosition;
    [NonSerialized] private Vector3 originalLocalScale;
    [NonSerialized] private bool originalTransformCaptured;

    public void CaptureOriginalTransform()
    {
        if (sailRoot == null)
        {
            Debug.LogWarning("SailRigSetup: Sail root has not been assigned.");
            return;
        }

        originalLocalPosition = sailRoot.localPosition;
        originalLocalScale = sailRoot.localScale;

        originalTransformCaptured = true;
    }

    public Vector3 GetTargetLocalPosition(SailSize size)
    {
        if (!originalTransformCaptured)
            return Vector3.zero;

        Vector3 offset = Vector3.zero;

        switch (size)
        {
            case SailSize.Closed:
                offset = closedPositionOffset;
                break;

            case SailSize.OneThird:
                offset = oneThirdPositionOffset;
                break;

            case SailSize.TwoThirds:
                offset = twoThirdsPositionOffset;
                break;

            case SailSize.ThreeThirds:
                offset = threeThirdsPositionOffset;
                break;
        }

        return originalLocalPosition + offset;
    }

    public Vector3 GetTargetLocalScale(SailSize size)
    {
        if (!originalTransformCaptured)
            return Vector3.one;

        float multiplier = 1f;

        switch (size)
        {
            case SailSize.Closed:
                multiplier = closedScale;
                break;

            case SailSize.OneThird:
                multiplier = oneThirdScale;
                break;

            case SailSize.TwoThirds:
                multiplier = twoThirdsScale;
                break;

            case SailSize.ThreeThirds:
                multiplier = threeThirdsScale;
                break;
        }

        return originalLocalScale * multiplier;
    }

    public void ApplyTransform(Vector3 position, Vector3 scale)
    {
        if (sailRoot == null)
            return;

        sailRoot.localPosition = position;
        sailRoot.localScale = scale;
    }

    public void ApplyVisuals(SailSize size, SailCondition condition)
    {
        // Keep the current sail visual active while a closing animation plays.
        // The visuals are hidden by HideVisuals() once the transition finishes.
        if (size == SailSize.Closed)
            return;

        if (visuals != null)
            visuals.Show(condition);
    }

    public void HideVisuals()
    {
        if (visuals != null)
            visuals.Show(SailCondition.Closed);
    }
}

public class SailController : MonoBehaviour
{
    [Header("Starting State")]
    [SerializeField] private SailSize startingSailSize = SailSize.Closed;

    [Header("Sail Size Transition")]
    [Min(0.01f)]
    [SerializeField] private float sailTransitionDuration = 0.5f;

    [Header("Automatic Wind Changes")]
    [SerializeField] private bool automaticWindChanges = true;
    [Min(1f)] [SerializeField] private float minimumWindChangeInterval = 80f;
    [Min(1f)] [SerializeField] private float maximumWindChangeInterval = 200f;

    [Header("Sail Damage")]
    [Min(0.1f)] [SerializeField] private float secondsBeforeTearing = 5f;

    [Header("Sail Speed Bonuses")]
    [Min(0f)] [SerializeField] private float firmSailBonusKnots = 5f;
    [Min(0f)] [SerializeField] private float strainedSailBonusKnots = 7f;

    [Header("Jib Setup")]
    [SerializeField] private SailRigSetup jib = new SailRigSetup();

    [Header("Mainsail Setup")]
    [SerializeField] private SailRigSetup mainsail = new SailRigSetup();

    private float windChangeTimer;
    private float strainTimer;
    private bool strainTimerRunning;
    private bool isTorn;

    private Coroutine sailTransition;

    public SailSize CurrentSailSize { get; private set; }
    public WindLevel CurrentWind { get; private set; }
    public SailCondition CurrentCondition { get; private set; }

    public float SpeedBonusKnots
    {
        get
        {
            if (CurrentCondition == SailCondition.Firm)
                return firmSailBonusKnots;

            if (CurrentCondition == SailCondition.Strained)
                return strainedSailBonusKnots;

            return 0f;
        }
    }

    public bool IsTorn { get { return isTorn; } }

    public float StrainTimeRemaining
    {
        get
        {
            return strainTimerRunning
                ? Mathf.Max(0f, strainTimer)
                : 0f;
        }
    }

    public float WindChangeTimeRemaining
    {
        get
        {
            return automaticWindChanges
                ? Mathf.Max(0f, windChangeTimer)
                : 0f;
        }
    }

    private void Awake()
    {
        if (jib != null)
            jib.CaptureOriginalTransform();

        if (mainsail != null)
            mainsail.CaptureOriginalTransform();
    }

    private void Start()
    {
        CurrentSailSize = startingSailSize;

        // Always begin with light wind. Automatic changes can alter it later.
        CurrentWind = WindLevel.LightWind;

        ScheduleNextWindChange();
        RefreshSailCondition();

        ApplyStartingTransforms();

        // Ensure sails that begin closed are hidden after their initial setup.
        if (CurrentSailSize == SailSize.Closed)
            HideSailVisuals();
    }

    private void Update()
    {
        UpdateWindTimer();
        UpdateStrainTimer();
    }

    private void ApplyStartingTransforms()
    {
        if (jib != null)
        {
            jib.ApplyTransform(
                jib.GetTargetLocalPosition(CurrentSailSize),
                jib.GetTargetLocalScale(CurrentSailSize)
            );
        }

        if (mainsail != null)
        {
            mainsail.ApplyTransform(
                mainsail.GetTargetLocalPosition(CurrentSailSize),
                mainsail.GetTargetLocalScale(CurrentSailSize)
            );
        }
    }

    private void UpdateWindTimer()
    {
        if (!automaticWindChanges)
            return;

        windChangeTimer -= Time.deltaTime;

        if (windChangeTimer <= 0f)
        {
            ChangeWindByOneLevel();
            ScheduleNextWindChange();
        }
    }

    private void UpdateStrainTimer()
    {
        if (!strainTimerRunning || isTorn)
            return;

        strainTimer -= Time.deltaTime;

        if (strainTimer <= 0f)
        {
            strainTimer = 0f;
            strainTimerRunning = false;
            isTorn = true;

            // Torn sails are always forced to 3/3.
            CurrentSailSize = SailSize.ThreeThirds;

            RefreshSailCondition();

            // Transition both sails to their 3/3 transforms.
            StartSailTransition();

            Debug.Log("The jib and mainsail have torn!", this);
        }
    }

    private void ScheduleNextWindChange()
    {
        float min = Mathf.Max(1f, minimumWindChangeInterval);
        float max = Mathf.Max(min, maximumWindChangeInterval);

        windChangeTimer = UnityEngine.Random.Range(min, max);
    }

    private void ChangeWindByOneLevel()
    {
        int current = (int)CurrentWind;
        int next;

        if (current <= 0)
            next = 1;
        else if (current >= 4)
            next = 3;
        else
            next = current +
                (UnityEngine.Random.value < 0.5f ? -1 : 1);

        CurrentWind = (WindLevel)next;

        RefreshSailCondition();

        Debug.Log("Wind changed to: " + CurrentWind, this);
    }

    public void IncreaseSailSize()
    {
        SetSailSize(
            (SailSize)Mathf.Clamp(
                (int)CurrentSailSize + 1, 0, 3
            )
        );
    }

    public void DecreaseSailSize()
    {
        SetSailSize(
            (SailSize)Mathf.Clamp(
                (int)CurrentSailSize - 1, 0, 3
            )
        );
    }

    public void SetSailSize(SailSize newSize)
    {
        // Players cannot change torn sail size
        if (isTorn)
            return;

        newSize = (SailSize)Mathf.Clamp((int)newSize, 0, 3);

        if (newSize == CurrentSailSize)
            return;

        CurrentSailSize = newSize;

        RefreshSailCondition();

        StartSailTransition();
    }

    private void StartSailTransition()
    {
        if (sailTransition != null)
            StopCoroutine(sailTransition);

        sailTransition = StartCoroutine(
            TransitionSails(CurrentSailSize)
        );
    }

    private IEnumerator TransitionSails(SailSize targetSize)
    {
        float duration = Mathf.Max(0.01f, sailTransitionDuration);

        Vector3 jibStartPosition = jib != null && jib.sailRoot != null
            ? jib.sailRoot.localPosition
            : Vector3.zero;

        Vector3 jibStartScale = jib != null && jib.sailRoot != null
            ? jib.sailRoot.localScale
            : Vector3.one;

        Vector3 mainStartPosition = mainsail != null && mainsail.sailRoot != null
            ? mainsail.sailRoot.localPosition
            : Vector3.zero;

        Vector3 mainStartScale = mainsail != null && mainsail.sailRoot != null
            ? mainsail.sailRoot.localScale
            : Vector3.one;

        Vector3 jibTargetPosition = jib != null
            ? jib.GetTargetLocalPosition(targetSize)
            : Vector3.zero;

        Vector3 jibTargetScale = jib != null
            ? jib.GetTargetLocalScale(targetSize)
            : Vector3.one;

        Vector3 mainTargetPosition = mainsail != null
            ? mainsail.GetTargetLocalPosition(targetSize)
            : Vector3.zero;

        Vector3 mainTargetScale = mainsail != null
            ? mainsail.GetTargetLocalScale(targetSize)
            : Vector3.one;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            if (jib != null)
            {
                jib.ApplyTransform(
                    Vector3.Lerp(jibStartPosition, jibTargetPosition, smoothProgress),
                    Vector3.Lerp(jibStartScale, jibTargetScale, smoothProgress)
                );
            }

            if (mainsail != null)
            {
                mainsail.ApplyTransform(
                    Vector3.Lerp(mainStartPosition, mainTargetPosition, smoothProgress),
                    Vector3.Lerp(mainStartScale, mainTargetScale, smoothProgress)
                );
            }

            yield return null;
        }

        if (jib != null)
            jib.ApplyTransform(jibTargetPosition, jibTargetScale);

        if (mainsail != null)
            mainsail.ApplyTransform(mainTargetPosition, mainTargetScale);

        // Only hide the sail objects after their shrinking animation has completed.
        if (targetSize == SailSize.Closed)
            HideSailVisuals();

        sailTransition = null;
    }

    public void RepairSail()
    {
        if (!isTorn)
            return;

        isTorn = false;
        strainTimerRunning = false;
        strainTimer = 0f;

        // repaired sails are closed
        CurrentSailSize = SailSize.Closed;

        RefreshSailCondition();

        StartSailTransition();
    }

    private void RefreshSailCondition()
    {
        SailCondition newCondition = CalculateCondition();

        if (newCondition == SailCondition.Strained)
        {
            if (!strainTimerRunning)
            {
                strainTimer = secondsBeforeTearing;
                strainTimerRunning = true;
            }
        }
        else
        {
            strainTimerRunning = false;
            strainTimer = 0f;
        }

        CurrentCondition = newCondition;

        UpdateSailVisuals();
    }

    private SailCondition CalculateCondition()
    {
        if (isTorn)
            return SailCondition.Torn;

        if (CurrentSailSize == SailSize.Closed)
            return SailCondition.Closed;

        if (CurrentWind == WindLevel.NoWind)
            return SailCondition.Loose;

        if (CurrentWind == WindLevel.StormWind)
            return SailCondition.Strained;

        int optimalSize;

        switch (CurrentWind)
        {
            case WindLevel.LightWind:
                optimalSize = 3;
                break;

            case WindLevel.FairWind:
                optimalSize = 2;
                break;

            case WindLevel.StrongWind:
                optimalSize = 1;
                break;

            default:
                return SailCondition.Loose;
        }

        int deployedSize = (int)CurrentSailSize;

        if (deployedSize < optimalSize)
            return SailCondition.Loose;

        if (deployedSize == optimalSize)
            return SailCondition.Firm;

        return SailCondition.Strained;
    }

    private void UpdateSailVisuals()
    {
        if (jib != null)
            jib.ApplyVisuals(CurrentSailSize, CurrentCondition);

        if (mainsail != null)
            mainsail.ApplyVisuals(CurrentSailSize, CurrentCondition);
    }

    private void HideSailVisuals()
    {
        if (jib != null)
            jib.HideVisuals();

        if (mainsail != null)
            mainsail.HideVisuals();
    }
}
