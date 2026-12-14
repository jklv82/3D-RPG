using System.Runtime.CompilerServices;

// 데이터 생성용 팩토리(Create) 같은 내부 API는 테스트와 에디터 툴에만 연다.
[assembly: InternalsVisibleTo("SquadLegends.Battle.Tests")]
[assembly: InternalsVisibleTo("SquadLegends.Editor")]
