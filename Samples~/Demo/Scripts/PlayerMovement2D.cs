using UnityEngine;
using UnityEngine.InputSystem;

namespace JFCartier.Whenever.Samples
{
    /// <summary>
    /// Bare-bones side-view controller for the 2D example scene: A / D (or the arrow keys) to walk, Space to
    /// jump, Shift to run. Reads Input System directly (no .inputactions asset), like the 3D PlayerMovement.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMovement2D : MonoBehaviour
    {
        public float moveSpeed = 6f;
        public float sprintMultiplier = 1.6f;
        public float jumpSpeed = 9.5f;

        private Rigidbody2D m_Body;
        private Collider2D m_Collider;
        private ContactFilter2D m_Ground;
        private readonly RaycastHit2D[] m_Hits = new RaycastHit2D[4];
        private float m_Input;
        private bool m_Run;
        private bool m_JumpRequested;

        private void Awake()
        {
            m_Body = GetComponent<Rigidbody2D>();
            m_Collider = GetComponent<Collider2D>();
            m_Ground = new ContactFilter2D { useTriggers = false };
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            m_Input = 0f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) m_Input += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) m_Input -= 1f;
            m_Run = keyboard.shiftKey.isPressed;
            if (keyboard.spaceKey.wasPressedThisFrame) m_JumpRequested = true;
        }

        private void FixedUpdate()
        {
            Vector2 velocity = m_Body.linearVelocity;
            velocity.x = m_Input * (m_Run ? moveSpeed * sprintMultiplier : moveSpeed);

            if (m_JumpRequested && IsGrounded()) velocity.y = jumpSpeed;
            m_JumpRequested = false;

            m_Body.linearVelocity = velocity;
        }

        // Something solid right under the feet (triggers don't count).
        private bool IsGrounded()
        {
            Bounds bounds = m_Collider.bounds;
            int hits = Physics2D.BoxCast(new Vector2(bounds.center.x, bounds.min.y + 0.05f),
                new Vector2(bounds.size.x * 0.9f, 0.05f), 0f, Vector2.down, m_Ground, m_Hits, 0.1f);

            for (int i = 0; i < hits; i++)
            {
                if (m_Hits[i].collider != m_Collider) return true;
            }

            return false;
        }
    }
}
