using UnityEngine;

namespace Semicolon.Games.Puzzle
{
    // VR 콘솔의 밸브 하나에 붙이는 연결용 컴포넌트.
    // 손으로 밸브를 누르거나 돌렸을 때 Press()를 호출하면 PuzzleManager(서버)에 요청이 간다.
    // 정답인지 아닌지는 여기서 판단하지 않는다. 서버만 판정한다.
    public sealed class PuzzleValve : MonoBehaviour
    {
        [SerializeField] private PuzzleManager manager;
        [Tooltip("PuzzleManager의 valves 배열에서 이 밸브의 위치 (0부터 시작)")]
        [SerializeField] private int valveIndex;

        public void Bind(PuzzleManager station, int index)
        {
            manager = station;
            valveIndex = index;
        }

        public bool Matches(PuzzleManager station, int index) => manager == station && valveIndex == index;

        public void Press()
        {
            if (manager != null && manager.IsSpawned) manager.SubmitValveRpc(valveIndex, manager.Seed.Value, manager.Solved.Value, manager.Revision.Value);
        }
    }
}
