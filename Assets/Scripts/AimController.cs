using UnityEngine;
using LastPush.Networking;

namespace LastPush.Gameplay
{
    // Carrom style aiming for this machine only: drag back, the robot goes the other way.
    // The arrow is a plain local object, so other players never see it.
    public class AimController : MonoBehaviour
    {
        [SerializeField] private Material arrowMaterial;

        // Drag this part of the screen height for full force.
        [SerializeField] private float fullForceDrag = 0.3f;

        // Read by NetworkManager.OnInput.
        public static PlayerInputData CurrentInput { get; private set; }

        private Vector2 dragStart;
        private bool isDragging;
        private Vector3 aimDirection;
        private float aimPower;

        private Transform arrow;
        private Mesh arrowMesh;

        private void Awake()
        {
            var go = new GameObject("AimArrow", typeof(MeshFilter), typeof(MeshRenderer));
            arrowMesh = new Mesh();
            go.GetComponent<MeshFilter>().mesh = arrowMesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = arrowMaterial;
            arrow = go.transform;
            go.SetActive(false);
        }

        private void OnDisable()
        {
            CurrentInput = default;

            if (arrow != null)
                arrow.gameObject.SetActive(false);
        }

        private void Update()
        {
            RoundManager round = RoundManager.Instance;
            PlayerMovement robot = PlayerMovement.Local;

            if (robot == null || round == null || round.Phase != RoundPhase.Planning)
            {
                isDragging = false;
                aimDirection = Vector3.zero;
                aimPower = 0f;
                CurrentInput = default;
                arrow.gameObject.SetActive(false);
                return;
            }

            // Mouse on PC; Unity reports the first finger as the mouse on touch screens.
            if (Input.GetMouseButtonDown(0))
            {
                dragStart = Input.mousePosition;
                isDragging = true;
            }

            if (isDragging)
            {
                SetPull(dragStart - (Vector2)Input.mousePosition);

                if (Input.GetMouseButtonUp(0))
                    isDragging = false;
            }

            DrawArrow(robot);
        }

        // pull is in screen pixels, pointing from the finger back to where the drag started.
        public void SetPull(Vector2 pull)
        {
            PlayerMovement robot = PlayerMovement.Local;

            if (robot == null || pull.sqrMagnitude < 100f)
            {
                aimPower = 0f;
            }
            else
            {
                Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                aimDirection = (yaw * new Vector3(pull.x, 0f, pull.y)).normalized;
                aimPower = Mathf.Clamp01(pull.magnitude / (Screen.height * fullForceDrag));
            }

            CurrentInput = new PlayerInputData
            {
                Direction = new Vector2(aimDirection.x, aimDirection.z),
                Force = robot != null ? aimPower * robot.MaxForce : 0f
            };
        }

        private void DrawArrow(PlayerMovement robot)
        {
            bool visible = aimPower > 0f;
            arrow.gameObject.SetActive(visible);

            if (!visible)
                return;

            Vector3 origin = robot.transform.position;
            arrow.SetPositionAndRotation(
                new Vector3(origin.x, origin.y + 2.4f, origin.z) + aimDirection * 0.6f,
                Quaternion.LookRotation(aimDirection)
            );

            float length = Mathf.Lerp(1f, 4f, aimPower);
            float neck = length - 0.6f;

            arrowMesh.Clear();
            arrowMesh.vertices = new[]
            {
                new Vector3(-0.15f, 0f, 0f), new Vector3(0.15f, 0f, 0f),
                new Vector3(0.15f, 0f, neck), new Vector3(-0.15f, 0f, neck),
                new Vector3(-0.45f, 0f, neck), new Vector3(0.45f, 0f, neck),
                new Vector3(0f, 0f, length)
            };
            arrowMesh.triangles = new[] { 0, 3, 2, 0, 2, 1, 4, 6, 5 };
            arrowMesh.RecalculateBounds();
        }
    }
}
