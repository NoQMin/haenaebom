using UnityEngine;

namespace GigaCoffee
{
    /// <summary>
    /// 3D 모델 위의 화면 자리 (예: 키오스크 디스플레이). 메쉬는 없고 네 모서리 정보만 가진다.
    /// 실제 화면 내용은 웹 페이지의 iframe이 이 사각형 위에 겹쳐 그린다.
    /// 오브젝트의 위치가 화면 중심, 로컬 -z가 화면이 바라보는 쪽, size가 화면 가로/세로(로컬 단위).
    /// </summary>
    public class ScreenSurface : MonoBehaviour
    {
        [Tooltip("화면 가로/세로 (로컬 단위)")]
        [SerializeField] private Vector2 size = new Vector2(0.4f, 0.64f);

        public Vector2 Size => size;

        /// <summary>빌더에서 화면 크기를 지정할 때 사용.</summary>
        public void Configure(Vector2 screenSize)
        {
            size = screenSize;
        }

        /// <summary>
        /// 네 모서리의 월드 좌표를 채운다. 순서: 왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래 (정면에서 볼 때).
        /// corners는 길이 4 이상이어야 한다.
        /// </summary>
        public void GetWorldCorners(Vector3[] corners)
        {
            Vector2 h = size * 0.5f;
            corners[0] = transform.TransformPoint(new Vector3(-h.x, -h.y, 0f));
            corners[1] = transform.TransformPoint(new Vector3(-h.x, h.y, 0f));
            corners[2] = transform.TransformPoint(new Vector3(h.x, h.y, 0f));
            corners[3] = transform.TransformPoint(new Vector3(h.x, -h.y, 0f));
        }

        // 씬 뷰에서 화면 자리를 보이게 하는 표시 (게임에는 그려지지 않음)
        private void OnDrawGizmos()
        {
            var c = new Vector3[4];
            GetWorldCorners(c);
            Gizmos.color = Color.cyan;
            for (int i = 0; i < 4; i++) Gizmos.DrawLine(c[i], c[(i + 1) % 4]);
        }
    }
}
