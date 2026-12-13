using System;
using System.Collections;
using GigaCoffee.Data;
using UnityEngine;

namespace GigaCoffee
{
    /// <summary>
    /// 사용자가 할 동작을 보여 주는 안내: 반투명한 "유령" 복제 물건이 해야 할 움직임(돌리기/옮기기/뽑기)을
    /// 되풀이해 보여 준다. 매번 스르르 나타나 → 부드럽게 움직이고 → 스르르 사라진다.
    /// 움직임은 path(0~1) 함수로 받는다. 자세는 유령의 부모 기준 로컬 값 (진짜 물건과 같은 부모).
    /// 투명도는 MaterialPropertyBlock으로 바꿔 머티리얼 에셋은 건드리지 않는다.
    /// </summary>
    public class ActionHint : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private KioskIntroSettings settings;
        [Tooltip("반투명 유령 물건 (진짜 물건의 복제, 같은 부모)")]
        [SerializeField] private Transform ghost;

        private Func<float, Pose> path;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private Color baseColor, emissionColor;

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(KioskIntroSettings introSettings, Transform ghostModel)
        {
            settings = introSettings;
            ghost = ghostModel;
        }

        private void Awake()
        {
            renderers = ghost.GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
            var mat = renderers[0].sharedMaterial; // 유령은 모든 렌더러가 같은 머티리얼 하나
            baseColor = mat.GetColor(BaseColorId);
            emissionColor = mat.GetColor(EmissionColorId);
            Hide();
        }

        /// <summary>유령이 path(0→1) 움직임을 되풀이하게 한다.</summary>
        public void Show(Func<float, Pose> motion)
        {
            StopAllCoroutines();
            path = motion;
            SetFade(0f);
            ghost.gameObject.SetActive(true);
            StartCoroutine(Loop());
        }

        /// <summary>안내를 숨긴다.</summary>
        public void Hide()
        {
            StopAllCoroutines();
            ghost.gameObject.SetActive(false);
        }

        // 시작 자세에서 나타남 → 끝 자세로 움직임 → 끝에서 사라짐 → 잠깐 쉼 → 처음부터
        private IEnumerator Loop()
        {
            float fade = Mathf.Max(0.01f, settings.HintFadeSeconds);
            float move = Mathf.Max(0.01f, settings.HintMoveSeconds);
            while (true)
            {
                Place(0f);
                for (float t = 0f; t < fade; t += Time.deltaTime) { SetFade(t / fade); yield return null; }
                SetFade(1f);
                for (float t = 0f; t < move; t += Time.deltaTime)
                {
                    Place(Mathf.SmoothStep(0f, 1f, t / move));
                    yield return null;
                }
                Place(1f);
                for (float t = 0f; t < fade; t += Time.deltaTime) { SetFade(1f - t / fade); yield return null; }
                SetFade(0f);
                yield return new WaitForSeconds(settings.HintPauseSeconds);
            }
        }

        private void Place(float k)
        {
            Pose pose = path(k);
            ghost.SetLocalPositionAndRotation(pose.position, pose.rotation);
        }

        /// <summary>유령 투명도와 빛남을 f(0~1)배로 맞춘다.</summary>
        private void SetFade(float f)
        {
            block.SetColor(BaseColorId, new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * f));
            block.SetColor(EmissionColorId, emissionColor * f);
            foreach (var r in renderers) r.SetPropertyBlock(block);
        }
    }
}
