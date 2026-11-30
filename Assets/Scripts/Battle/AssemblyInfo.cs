using System.Runtime.CompilerServices;

// 로직 테스트가 전투 안쪽(보호막 겹 BattleUnit.AddShield·TickShields 등)을 직접 시험할 수 있게 (#294). 화면 코드에는 그대로 숨김
[assembly: InternalsVisibleTo("WordRPG.Tests.EditMode")]
