using UnityEngine;

namespace Codebreaker
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class BunkerOperator : MonoBehaviour
    {
        public Sprite[] walkFrames;
        public SpriteRenderer body;
        public SpriteRenderer dispatch;
        public float walkSpeed = 3.4f, runSpeed = 5.4f;
        private Rigidbody2D physicsBody;
        private Vector2 movement;
        private int direction = 2;
        private float stride, nextStep;
        private BunkerWorld world;
        private AudioSource footsteps;
        private AudioClip step;
        public bool Moving => movement.sqrMagnitude > 0.01f;

        private void Awake()
        {
            physicsBody = GetComponent<Rigidbody2D>();
            world = GetComponentInParent<BunkerWorld>();
            footsteps = gameObject.AddComponent<AudioSource>();
            var samples = new float[2205];
            var random = new System.Random(17);
            for (int i = 0; i < samples.Length; i++)
                samples[i] = (float)(random.NextDouble() - 0.5) * Mathf.Exp(-i / 250f) * 0.24f;
            step = AudioClip.Create("Boot on concrete", samples.Length, 1, 22050, false);
            step.SetData(samples, 0);
        }

        private void Update()
        {
            movement = Vector2.zero;
            if (world != null && world.Game != null && world.Game.CanWalkBunker)
            {
                movement = new Vector2((Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) -
                    (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                    (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) -
                    (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0)).normalized;
            }
            bool running = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Moving)
            {
                direction = Mathf.Abs(movement.x) > Mathf.Abs(movement.y) ? (movement.x < 0 ? 1 : 3) : movement.y > 0 ? 2 : 0;
                stride += Time.deltaTime * (running ? 12 : 8);
                if (Time.time > nextStep)
                {
                    nextStep = Time.time + (running ? 0.25f : 0.36f);
                    if (!world.Game.SoundMuted) { footsteps.pitch = Random.Range(0.85f, 1.15f); footsteps.PlayOneShot(step, 0.65f); }
                }
            }
            else stride = 0;
            if (body != null && walkFrames != null && walkFrames.Length == 16)
            {
                body.sprite = walkFrames[direction * 4 + (Moving ? (int)stride % 4 : 0)];
                body.sortingOrder = 100 - Mathf.RoundToInt(transform.position.y * 10);
                body.transform.localPosition = new Vector3(0, Moving ? Mathf.Sin(stride * Mathf.PI) * 0.025f : Mathf.Sin(Time.time * 2) * 0.01f, 0);
            }
            if (dispatch != null)
            {
                dispatch.enabled = world != null && world.Game != null && world.Game.CarryingEvidence;
                dispatch.sortingOrder = body.sortingOrder + 1;
                dispatch.transform.localPosition = new Vector3(direction == 1 ? -0.35f : 0.35f, 0.35f, 0);
            }
            movement *= running ? runSpeed : walkSpeed;
        }

        private void FixedUpdate()
        {
            physicsBody.MovePosition(physicsBody.position + movement * Time.fixedDeltaTime);
        }
        public void ResetPosition(Vector2 position)
        {
            if (physicsBody == null) physicsBody = GetComponent<Rigidbody2D>();
            physicsBody.position = position; transform.position = position;
            physicsBody.linearVelocity = Vector2.zero; movement = Vector2.zero; direction = 2;
        }
        private void OnDestroy() { if (step != null) Destroy(step); }
    }
}
