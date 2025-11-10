using UnityEngine;
using System.Collections;

public class KinectPenaltyKick : MonoBehaviour
{
    [Header("Game Objects")]
    public Rigidbody soccerBall;
    public Transform penaltySpot;

    [Header("Kick Physics")]
    public float minKickPower = 10f;
    public float maxKickPower = 35f;
    public float powerMultiplier = 0.6f;
    public float powerCurve = 1.8f;
    public float followThroughMultiplier = 1.5f;

    [Header("Direction Control")]
    public float maxKickAngle = 45f;  // Fixed typo in variable name (was maxKickAngle)
    public float directionSmoothing = 0.2f;
    public float minUpwardRatio = 0.1f;
    public float maxUpwardRatio = 0.5f;
    public float maxCurveAmount = 2f;  // Properly declared curve amount

    [Header("Height Control")]
    public float minHeight = 0.5f;
    public float maxHeight = 10f;
    public float heightSensitivity = 1.2f;
    

    private KinectManager kinectManager;
    private Vector3 lastFootPos;
    private Quaternion lastFootRotation;
    private bool isFootTracked = false;
    private bool kickInProgress = false;
    private float currentPower = 0f;
    private Vector3 kickDirection;
    private bool isKickingEnabled = true;
    private Vector3 initialBallPosition;
    private float maxFootHeightDuringKick = 0f;
    private Vector3 kickStartPos;

    void Start()
    {
        kinectManager = KinectManager.Instance;
        initialBallPosition = soccerBall.transform.position;
        ResetBall();
    }

    void Update()
    {
        if (!isKickingEnabled) return;

        if (kinectManager && kinectManager.IsInitialized() && kinectManager.IsUserDetected())
        {
            long userId = kinectManager.GetPrimaryUserID();
            int jointIndex = (int)KinectInterop.JointType.FootRight;

            if (kinectManager.IsJointTracked(userId, jointIndex))
            {
                Vector3 footPos = kinectManager.GetJointPosition(userId, jointIndex);
                Quaternion footRotation = kinectManager.GetJointOrientation(userId, jointIndex, false);

                if (isFootTracked)
                {
                    Vector3 velocity = (footPos - lastFootPos) / Time.deltaTime;

                    if (kickInProgress)
                    {
                        maxFootHeightDuringKick = Mathf.Max(maxFootHeightDuringKick, footPos.y);
                    }

                    if (!kickInProgress && velocity.z > 0.5f)
                    {
                        kickInProgress = true;
                        kickStartPos = footPos;
                        maxFootHeightDuringKick = footPos.y;
                    }
                    else if (kickInProgress && velocity.z < -0.5f)
                    {
                        float kickDistance = Vector3.Distance(kickStartPos, footPos);
                        float kickSpeed = kickDistance / Time.deltaTime;

                        currentPower = CalculateKickPower(kickSpeed, footPos.y - kickStartPos.y);
                        kickDirection = CalculateKickDirection(footRotation, footPos);

                        ExecuteKick();
                        kickInProgress = false;
                        maxFootHeightDuringKick = 0f;
                    }

                    lastFootPos = footPos;
                    lastFootRotation = footRotation;
                }
                else
                {
                    lastFootPos = footPos;
                    lastFootRotation = footRotation;
                    isFootTracked = true;
                }
            }
        }
    }

    float CalculateKickPower(float kickSpeed, float verticalMovement)
    {
        float speedPower = Mathf.Pow(Mathf.Clamp01((kickSpeed * powerMultiplier - minKickPower) /
                               (maxKickPower - minKickPower)), powerCurve);
        float followThroughBonus = Mathf.Clamp01(verticalMovement * followThroughMultiplier);
        return Mathf.Lerp(minKickPower, maxKickPower, speedPower) * (1f + followThroughBonus * 0.3f);
    }

    Vector3 CalculateKickDirection(Quaternion footRotation, Vector3 footPos)
    {
        Vector3 footForward = footRotation * Vector3.forward;
        float horizontalAngle = Vector3.SignedAngle(Vector3.forward, footForward, Vector3.up);
        float horizontalInfluence = Mathf.Clamp(horizontalAngle / maxKickAngle, -1f, 1f);

        float heightRatio = Mathf.Clamp01((maxFootHeightDuringKick - initialBallPosition.y) * heightSensitivity);
        float upwardRatio = Mathf.Lerp(minUpwardRatio, maxUpwardRatio, heightRatio);

        return new Vector3(
            horizontalInfluence * 0.5f,
            upwardRatio,
            1f - Mathf.Abs(horizontalInfluence) * 0.3f
        ).normalized;
    }

    void ExecuteKick()
    {
        if (!isKickingEnabled) return;

        // Apply main force
        soccerBall.AddForce(kickDirection * currentPower, ForceMode.VelocityChange);

        // Apply curve effect using the maxCurveAmount parameter
        float curveEffect = kickDirection.x * maxCurveAmount;
        soccerBall.AddTorque(0, -curveEffect, 0, ForceMode.Impulse);

        isKickingEnabled = false;
        StartCoroutine(ResetAfterDelay(3f));
    }

    IEnumerator ResetAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ResetBall();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Goal"))
        {
            Debug.Log("GOAL!");
        } else if(other.CompareTag("Scoccer Ball"))
        {
            Debug.Log("SAVE by Goalkeeper!");
        }
    }
    void ResetBall()
    {
        soccerBall.velocity = Vector3.zero;
        soccerBall.angularVelocity = Vector3.zero;
        soccerBall.transform.position = initialBallPosition;
        soccerBall.transform.rotation = Quaternion.identity;
        //GoalkeeperAI.Instance.ResetKeeper();
        currentPower = 0f;
        isKickingEnabled = true;
        kickInProgress = false;
        maxFootHeightDuringKick = 0f;
    }
}