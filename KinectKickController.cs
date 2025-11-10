using UnityEngine;

public class KinectKickControl : MonoBehaviour
{
    [Header("References")]
    public FreekickCore freekickCore;
    public float powerMultiplier = 0.2f;
    public float curveMultiplier = 0.1f;
    public float minKickVelocity = 1.5f;

    private KinectManager kinectManager;
    private Vector3 lastFootPos;
    private bool isFootTracked = false;
    private bool kickDetected = false;

    void Start()
    {
        kinectManager = KinectManager.Instance;
    }

    void Update()
    {
        if (!freekickCore.IsShooting || freekickCore.IsBallHit) return;

        if (kinectManager && kinectManager.IsInitialized() && kinectManager.IsUserDetected())
        {
            long userId = kinectManager.GetPrimaryUserID();
            int jointIndex = (int)KinectInterop.JointType.FootRight;

            if (kinectManager.IsJointTracked(userId, jointIndex))
            {
                Vector3 footPos = kinectManager.GetJointPosition(userId, jointIndex);

                if (isFootTracked)
                {
                    Vector3 velocity = (footPos - lastFootPos) / Time.deltaTime;

                    // Detect kick motion (forward and slightly upward)
                    if (!kickDetected && velocity.z > minKickVelocity && velocity.y > 0)
                    {
                        kickDetected = true;
                    }
                    else if (kickDetected && velocity.z < -minKickVelocity * 0.5f)
                    {
                        // Execute the kick when foot pulls back
                        ExecuteKick(velocity);
                        kickDetected = false;
                    }

                    lastFootPos = footPos;
                }
                else
                {
                    lastFootPos = footPos;
                    isFootTracked = true;
                }
            }
            else
            {
                isFootTracked = false;
                kickDetected = false;
            }
        }
    }

    void ExecuteKick(Vector3 kickVelocity)
    {
        // Calculate power based on kick velocity
        float power = Mathf.Clamp(kickVelocity.z * powerMultiplier, 5f, 30f);
        freekickCore.SetPower(power);

        // Calculate curve based on horizontal movement
        float curveX = kickVelocity.x * curveMultiplier;
        freekickCore.SetBallHitPosition(new Vector2(curveX, 0));

        // Trigger the kick
        freekickCore.TriggerKinectKick();
    }
}