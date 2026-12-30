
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
    [Tooltip("Animated loose-sail GameObject for this sail.")]
    public GameObject loose;

    [Tooltip("Animated firm/full-sail GameObject for this sail.")]
    public GameObject firm;

    [Tooltip("Animated strained-sail GameObject for this sail.")]
    public GameObject strained;

    [Tooltip("Animated torn-sail GameObject for this sail.")]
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
    public Vector3 oneThirdPositionOffset;
    public Vector3 twoThirdsPositionOffset;
    public Vector3 threeThirdsPositionOffset;

    [Header("Scale Multipliers By Sail Size")]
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
        Vector3 offset = Vector3.zero;

        switch (size)
        {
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
        float multiplier = 1f;

        switch (size)
        {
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
        if (visuals != null)
        {
            visuals.Show(
                size == SailSize.Closed
                    ? SailCondition.Closed
                    : condition
            );
        }
    }
}

public class SailController : MonoBehaviour
{
    [Header("Starting State")]
    [SerializeField] private SailSize startingSailSize = SailSize.Closed;
    [SerializeField] private WindLevel startingWind = WindLevel.LightWind;
    [SerializeField] private bool randomizeStartingWind = true;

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
        get { return strainTimerRunning ? Mathf.Max(0f, strainTimer) : 0f; }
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

        CurrentWind = randomizeStartingWind
            ? (WindLevel)UnityEngine.Random.Range(0, 5)
            : startingWind;

        ScheduleNextWindChange();

        RefreshSailCondition();

        // Apply starting sail size immediately.
        ApplyStartingTransforms();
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

            RefreshSailCondition();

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
        newSize = (SailSize)Mathf.Clamp((int)newSize, 0, 3);

        if (newSize == CurrentSailSize)
            return;

        CurrentSailSize = newSize;

        RefreshSailCondition();

        StartSailTransition();
    }

    private void StartSailTransition()
    {
        // Stop any previous transition.
        // The new transition starts from the current positions and scales.
        if (sailTransition != null)
        {
            StopCoroutine(sailTransition);
        }

        sailTransition = StartCoroutine(
            TransitionSails(CurrentSailSize)
        );
    }

    private IEnumerator TransitionSails(SailSize targetSize)
    {
        float duration = Mathf.Max(0.01f, sailTransitionDuration);

        // Capture starting transforms.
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

        // Calculate target transforms.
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

            // Smooth acceleration and deceleration of the transition.
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            // Move and scale jib.
            if (jib != null)
            {
                jib.ApplyTransform(
                    Vector3.Lerp(jibStartPosition, jibTargetPosition, smoothProgress),
                    Vector3.Lerp(jibStartScale, jibTargetScale, smoothProgress)
                );
            }

            // Move and scale mainsail independently.
            if (mainsail != null)
            {
                mainsail.ApplyTransform(
                    Vector3.Lerp(mainStartPosition, mainTargetPosition, smoothProgress),
                    Vector3.Lerp(mainStartScale, mainTargetScale, smoothProgress)
                );
            }

            yield return null;
        }

        // Ensure exact final transforms.
        if (jib != null)
            jib.ApplyTransform(jibTargetPosition, jibTargetScale);

        if (mainsail != null)
            mainsail.ApplyTransform(mainTargetPosition, mainTargetScale);

        sailTransition = null;
    }

    public void RepairSail()
    {
        isTorn = false;
        strainTimerRunning = false;
        strainTimer = 0f;

        RefreshSailCondition();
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
        if (CurrentSailSize == SailSize.Closed)
            return SailCondition.Closed;

        if (isTorn)
            return SailCondition.Torn;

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
}
