# NPC 애니메이션

각 폴더의 캐릭터 이름과 같은 프리팹을 씬에 배치하고 루트 Animator를 사용합니다. 원본 GLB의 Legacy Animation을 함께 사용하지 마세요.

- Default 폴더에 대기, 걷기, 달리기가 있습니다. MoveState(int)는 0 대기, 1 걷기, 2 달리기입니다. 위치 이동은 별도로 제어합니다.
- Dialogue 폴더는 대화 동작입니다. IsTalking(bool)이 true이면 이동 상태보다 우선합니다. false로 바꾸면 현재 MoveState로 복귀합니다. CombatNPC는 Shrug를 한 번 재생하고 마지막 자세를 유지합니다.
- Scientist/Actions의 세 동작은 자동 전환이 없습니다. Animator.CrossFadeInFixedTime("Base Layer.Wave_for_Help_4", 0.15f) 등으로 호출하고 종료 시 Idle, Walk, Run 또는 Dialogue로 직접 전환하세요. 나머지 상태 이름은 Walk_to_Sit, Sit_Cross_Legged입니다.

~~~csharp
animator.SetInteger("MoveState", 1);
animator.SetBool("IsTalking", true);
// 대화 종료 시 걷기로 복귀
animator.SetBool("IsTalking", false);
~~~

모델 원본은 Assets/Art/NPC에 있습니다. .anim 파일과 프리팹은 별도 복사본이므로 원본 변경 시 다시 확인하세요. 공유할 때는 원본과 .meta 파일도 함께 포함하세요.