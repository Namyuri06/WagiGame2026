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

    private float groundY;
    private float verticalSpeed;

    // 땅에 서 있는지 (애니메이션 등에서 읽는다)
    public bool IsGrounded { get; private set; } = true;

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
        transform.Translate(new Vector3(moveInput * moveSpeed * Time.deltaTime, 0, 0));

        UpdateJump();
    }

    // 스페이스바로 뛰어올랐다가 중력으로 내려와 바닥에 선다
    private void UpdateJump()
    {
        if (IsGrounded && Input.GetKeyDown(jumpKey))
        {
            verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
            IsGrounded = false;
        }

        if (IsGrounded)
        {
            return;
        }

        verticalSpeed -= gravity * Time.deltaTime;
        Vector3 position = transform.position;
        position.y += verticalSpeed * Time.deltaTime;

        if (position.y <= groundY)
        {
            position.y = groundY;
            verticalSpeed = 0f;
            IsGrounded = true;
        }

        transform.position = position;
    }
}
