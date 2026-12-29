using UnityEngine;

public class PlayerMove : MonoBehaviour
{
    public float moveSpeed = 5f;

    [Header("점프")]
    [SerializeField] private KeyCode jumpKey = KeyCode.Space;
    [Tooltip("최고 높이 (유닛)")]
    [SerializeField, Min(0.1f)] private float jumpHeight = 2.2f;
    [Tooltip("클수록 빨리 떨어진다")]
    [SerializeField, Min(1f)] private float gravity = 28f;

    [Header("발판")]
    [Tooltip("오브젝트 위치(그림 가운데)에서 발끝까지의 거리 (유닛)")]
    [SerializeField, Min(0f)] private float feetOffset = 1.06f;
    [Tooltip("발판 위에서 이 키를 누르면 아래로 내려간다")]
    [SerializeField] private KeyCode dropKey = KeyCode.S;
    [SerializeField] private KeyCode dropKeyAlt = KeyCode.DownArrow;
    [Tooltip("내려가기를 누른 뒤 발판을 무시하는 시간 (초)")]
    [SerializeField, Min(0f)] private float dropThroughTime = 0.25f;

    private float groundY;
    private float verticalSpeed;
    private float dropThroughTimer;

    // 땅에 서 있는지 (애니메이션 등에서 읽는다)
    public bool IsGrounded { get; private set; } = true;
    public float GroundY => groundY;

    // 발판 위에 서 있는지 (땅이 아니라)
    public bool IsOnPlatform { get; private set; }

    void Start()
    {
        // 시작할 때 서 있던 높이를 바닥으로 본다
        groundY = transform.position.y;
    }

    void Update()
    {
        // 좌우 방향키나 A/D 키 입력 받기
        float moveInput = Input.GetAxisRaw("Horizontal");

        // 직접 좌표를 이동시키는 코드
        // 키보드 입력이 없으면 모바일 조이스틱 값을 쓴다
        if (moveInput == 0f) moveInput = MobileControls.Stick.x;

        transform.Translate(new Vector3(moveInput * moveSpeed * Time.deltaTime, 0, 0));

        UpdateJump();
    }

    // 스페이스바로 뛰어올랐다가 중력으로 내려와 바닥이나 발판에 선다
    private void UpdateJump()
    {
        if (dropThroughTimer > 0f)
        {
            dropThroughTimer -= Time.deltaTime;
        }

        // 공중에서 누른 입력이 남지 않도록 매 프레임 꺼낸다
        bool jumpPressed = MobileControls.ConsumeJump() || Input.GetKeyDown(jumpKey);
        bool dropPressed = MobileControls.ConsumeDrop() || Input.GetKeyDown(dropKey) || Input.GetKeyDown(dropKeyAlt);

        if (IsGrounded)
        {
            if (jumpPressed)
            {
                verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
                IsGrounded = false;
                IsOnPlatform = false;
            }
            else if (IsOnPlatform && dropPressed)
            {
                // 발판에서 아래로 내려가기
                dropThroughTimer = dropThroughTime;
                verticalSpeed = 0f;
                IsGrounded = false;
                IsOnPlatform = false;
            }
            else
            {
                // 걸어가다 발판 끝을 벗어나면 떨어진다
                float supportY = FindStandY(transform.position.y + 0.02f);
                if (transform.position.y - supportY > 0.02f)
                {
                    verticalSpeed = 0f;
                    IsGrounded = false;
                    IsOnPlatform = false;
                }
                else
                {
                    return;
                }
            }
        }

        float previousY = transform.position.y;
        verticalSpeed -= gravity * Time.deltaTime;
        Vector3 position = transform.position;
        position.y += verticalSpeed * Time.deltaTime;

        // 올라가는 중에는 발판을 뚫고 지나가고, 내려올 때만 선다
        if (verticalSpeed <= 0f)
        {
            float standY = FindStandY(previousY + 0.01f);
            if (position.y <= standY)
            {
                position.y = standY;
                verticalSpeed = 0f;
                IsGrounded = true;
                IsOnPlatform = standY > groundY + 0.01f;
            }
        }

        transform.position = position;
    }

    // maxPivotY보다 낮은 곳 중에서 설 수 있는 가장 높은 위치 (땅 또는 발판)
    private float FindStandY(float maxPivotY)
    {
        float standY = groundY;

        if (dropThroughTimer <= 0f
            && Platform.TryFindSurfaceBelow(transform.position.x, maxPivotY - feetOffset, out float surfaceY))
        {
            standY = Mathf.Max(standY, surfaceY + feetOffset);
        }

        return standY;
    }
}
