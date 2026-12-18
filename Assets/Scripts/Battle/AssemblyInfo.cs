using System.Runtime.CompilerServices;

// 상태 전환·피해 적용 같은 내부 API는 게임 코드에 열지 않고, 테스트와 에디터 툴(시뮬레이터)에만 연다.
[assembly: InternalsVisibleTo("SquadLegends.Battle.Tests")]
[assembly: InternalsVisibleTo("SquadLegends.Game.Tests")]
[assembly: InternalsVisibleTo("SquadLegends.Editor")]
