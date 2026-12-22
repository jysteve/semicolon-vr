using UnityEngine;

namespace Semicolon.Games.Puzzle
{
    // VR 플레이어가 콘솔에서 보는 "밸브 하나"의 겉모습 데이터.
    // 글자 라벨 없이 색 + 모양으로만 구분한다. 색만 쓰면 색각이상 플레이어가 못 푸니까
    // 모양(shape)을 항상 함께 둔다.
    // 구획 코드(A-1 등)는 PuzzleManager가 따로 들고 있고, 어느 구획이 어느 밸브인지는
    // 매 판 새로 섞인다. 그래서 둘을 이 파일 안에 묶어두지 않았다.
    [CreateAssetMenu(menuName = "Semicolon/Puzzle/Valve Definition", fileName = "Valve_")]
    public sealed class ValveDefinition : ScriptableObject
    {
        [Tooltip("대화할 때 부르는 이름. 예: 파란 삼각형")]
        public string displayName = "파란 삼각형";

        public Color color = Color.white;

        [Tooltip("콘솔에 표시할 모양 스프라이트 (나중에 연결해도 됨)")]
        public Sprite shape;
    }
}
