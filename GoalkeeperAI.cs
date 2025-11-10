using UnityEngine;

public class GoalkeeperAI : MonoBehaviour
{
    public Transform ball;
    public float moveSpeed = 5f;
    public float maxMoveRange = 3f;

    private Vector3 initialPosition;
    public Animator animator;
    private string currentAnimation = "";

    public static GoalkeeperAI Instance;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        initialPosition = transform.position;
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (ball == null) return;

        Vector3 targetPosition = new Vector3(ball.position.x, transform.position.y, initialPosition.z);
        float distance = Vector3.Distance(initialPosition, targetPosition);

        if (distance <= maxMoveRange)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);

            float direction = ball.position.x - initialPosition.x;

            if (Mathf.Abs(direction) > 0.5f)
            {
                if (direction < 0 && currentAnimation != "DiveLeft")
                    PlayAnimation("DiveLeft");
                else if (direction > 0 && currentAnimation != "DiveRight")
                    PlayAnimation("DiveRight");
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("SoccerBall"))
        {
            Debug.Log("SAVE!");
            PlayAnimation("Save");
        }
    }

    private void PlayAnimation(string animationName)
    {
        if (animator && currentAnimation != animationName)
        {
            animator.CrossFade(animationName, 0.8f); // Smooth blend over 0.2 seconds
            currentAnimation = animationName;
        }
    }

    public void ResetKeeper()
    {
        transform.position = initialPosition;
        PlayAnimation("Idle");
    }
}
