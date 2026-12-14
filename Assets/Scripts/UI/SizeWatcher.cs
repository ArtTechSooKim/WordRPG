using System;
using UnityEngine;

namespace WordRPG.UI
{
    // 칸 크기가 바뀌면 알려 준다 — 픽셀 크기로 배치하는 목록이 화면 크기가 정해진 뒤에도 다시 맞추게 (#313 가방 성유물 칸)
    public class SizeWatcher : MonoBehaviour
    {
        public Action Changed { get; set; }

        private void OnRectTransformDimensionsChange() => Changed?.Invoke();
    }
}
