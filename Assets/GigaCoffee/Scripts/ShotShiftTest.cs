using System;
using UnityEngine;

namespace GigaCoffee
{
    /// <summary>
    /// 테스트용: 카메라가 키오스크 화면에 도착(iframe 표시)한 뒤, 샷을 조금씩 좌/우/위/아래 이동하고
    /// 좌우(요)/위아래(피치)로 돌려 iframe이 화면을 잘 따라가는지 확인한다.
    /// ShotFramer가 샷 위치를 정한 뒤(같은 프레임) 그 위에 흔들림을 더한다. 끝나면 이 컴포넌트를 끄면 된다.
    /// </summary>
    [DefaultExecutionOrder(-50)] // ShotFramer(-100) 다음, 시네머신 브레인(LateUpdate) 전
    public class ShotShiftTest : MonoBehaviour
    {
        /// <summary>한 단계: 샷 기준 이동(오른쪽 x, 위 y, 미터)과 회전(요, 피치, 도).</summary>
        [Serializable]
        private struct Step
        {
            public string label;
            public Vector2 move;
            public Vector2 yawPitch;
        }

        [SerializeField] private KioskIntroDirector director;
        [Tooltip("한 단계로 옮겨 가는 시간 (초)")]
        [SerializeField] private float moveSeconds = 0.8f;
        [Tooltip("한 단계에 머무는 시간 (초)")]
        [SerializeField] private float holdSeconds = 0.6f;
        [Tooltip("끝까지 돈 뒤 처음부터 반복")]
        [SerializeField] private bool loop = true;
        [SerializeField] private Step[] steps =
        {
            new Step { label = "left",       move = new Vector2(-0.15f, 0f) },
            new Step { label = "right",      move = new Vector2(0.15f, 0f) },
            new Step { label = "up",         move = new Vector2(0f, 0.12f) },
            new Step { label = "down",       move = new Vector2(0f, -0.12f) },
            new Step { label = "yaw left",   yawPitch = new Vector2(-8f, 0f) },
            new Step { label = "yaw right",  yawPitch = new Vector2(8f, 0f) },
            new Step { label = "pitch up",   yawPitch = new Vector2(0f, -6f) },
            new Step { label = "pitch down", yawPitch = new Vector2(0f, 6f) },
            new Step { label = "center" },
        };

        private bool running;
        private float startTime;

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(KioskIntroDirector introDirector) => director = introDirector;

        private void OnEnable() { if (director != null) director.Arrived += Begin; }
        private void OnDisable() { if (director != null) director.Arrived -= Begin; }

        private void Begin()
        {
            running = true;
            startTime = Time.time;
        }

        private void Update()
        {
            if (!running || steps.Length == 0) return;

            // 지금 어느 단계로 옮겨 가는 중인지 계산 (이전 단계 → 현재 단계, 부드럽게)
            float stepLength = moveSeconds + holdSeconds;
            float elapsed = Time.time - startTime;
            int index = Mathf.FloorToInt(elapsed / stepLength);
            if (index >= steps.Length)
            {
                if (!loop) { running = false; return; }
                index %= steps.Length;
            }
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed % stepLength) / moveSeconds));
            Step from = index > 0 ? steps[index - 1] : steps[steps.Length - 1];
            if (index == 0 && elapsed < stepLength) from = default; // 첫 단계는 제자리에서 출발
            Step to = steps[index];
            Vector2 move = Vector2.Lerp(from.move, to.move, t);
            Vector2 turn = Vector2.Lerp(from.yawPitch, to.yawPitch, t);

            transform.position += transform.right * move.x + transform.up * move.y;
            transform.rotation *= Quaternion.Euler(turn.y, turn.x, 0f);
        }
    }
}
