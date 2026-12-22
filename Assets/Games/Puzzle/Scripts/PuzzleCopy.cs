namespace Semicolon.Games.Puzzle
{
    internal static class PuzzleCopy
    {
        public const string Radio="관제센터입니다. 선내 산소 농도가 빠르게 떨어지고 있습니다.\n달 기지로 비상 착륙합니다. 착륙 전에 다섯 곳을 수리해 주세요.";
        public const string PracticeDone="연습 종료 · 본게임을 시작할까요?";
        public const string Practice="연습 · 시간과 실수 제한 없음";
        public const string Aim="밸브를 조준하세요";
        public const string Pinch="집기 또는 트리거로 누르세요";
        public const string Controls="PC 이동 WASD · 시점 마우스 · 문 열기 E · 달리기 Shift";
        public const string Report="빨간 표시로 가서 코드, 순서, 배선, 항로를 Quest 팀원에게 알려 주세요.";
        public const string Quest="조준하고 집기(트리거)로 밸브를 잠그고,\n순서 입력, 배선 연결, 항로 설정을 하세요.";
        public const string Rules="제한 시간 120초. 세 번 틀리거나 시간이 끝나면 실패합니다.";
        public const string Ready="준비되면 PC는 Enter, Quest는 집기를 길게 누르세요.";
        public const string Both="두 사람이 준비되면 시작합니다.";
        public const string Skip="길게 눌러 건너뛰기", Find="패널 찾기", Move="빨간 표시로 이동하세요";
        public const string Code="구획 코드를 전달하세요", Order="왼쪽부터 순서대로 읽어 주세요";
        public const string Guide="깃발까지 안전한 방향을 안내하세요", Route="원을 깃발로 옮기세요 · 경고 칸은 피하세요.";
        public const string Direction="방향은 Quest 팀원에게 한 칸씩 알려 주세요.";
        public const string Standby="대기 중", Wait="PC 안내를 기다리는 중";
        public const string Clear="산소 공급이 복구되었습니다. 착륙을 허가합니다.";
        public const string Win="달 기지에 도착했습니다. 모두 무사합니다.";
        public const string Fail="수리에 실패했습니다. 비상 상승 후 구조를 기다립니다.";
        public const string Retry="R: 다시 도전";
        public static string Score(PuzzleManager game)=>$"수리 {game.Solved.Value}/{game.Target} · 실수 {game.Mistakes.Value}회 · 남은 시간 {game.RemainingSeconds.Value}초";
    }
}
