# itch.io WebGL 배포 (비공개 테스트)

## 1. 빌드 전에 (필수)

이 브랜치의 변경은 아직 Unity에서 한 번도 컴파일·실행하지 않았습니다. 배포 전에 꼭:

1. `git pull` 후 Unity로 프로젝트를 열고 **Console에 컴파일 오류가 없는지** 확인합니다.
2. **Window › General › Test Runner › EditMode › Run All**. 실패가 있으면 고친 뒤 빌드합니다.
3. Play 모드로 한 번 끝까지 해 봅니다: 회원가입 → 로그인 → 덱 목록(스타터 덱 4개가 보이는지) → 대전 → 승패.

## 2. 빌드

**Tools › Build › WebGL for itch.io**

- 결과: `Builds/TrickalTCG-WebGL-0.1.0-alpha.zip` (버전은 Player Settings의 Version).
- itch.io용 설정(gzip 압축 + 압축 해제 대체, 1280×720)은 빌드할 때만 적용하고 끝나면 원래대로 돌립니다.
- 빌드는 수 분~수십 분 걸립니다. `Builds/` 폴더는 git에 올라가지 않습니다.

## 3. itch.io 업로드

1. **Create new project**
2. **Kind of project: HTML**
3. **Uploads**에 zip을 올리고 **This file will be played in the browser**를 체크합니다.
4. **Embed options**
   - Viewport dimensions: **1280 × 720**
   - **Fullscreen button** 켜기
   - Mobile friendly: 끄기 (모바일은 테스트하지 않았습니다)
5. **Visibility & access: Restricted**로 두고, 아는 사람에게만 링크를 공유합니다(비밀번호나 비밀 링크).
6. 저장 후 페이지를 열어 직접 한 판 해 봅니다.

## QA 시트

테스트 항목 83개와 버그 보고 양식: https://claude.ai/artifact/ELRHCx7w7bJeLnxkM6nJd4
(테스터와 공유하려면 시트 페이지에서 공유 설정을 바꾸거나, .xlsx로 내려받아 보내세요.)

## 테스터에게 알려 줄 것

- 계정과 덱은 **브라우저 안에만** 저장됩니다. 다른 브라우저·기기에서는 따로 가입해야 하고, 사이트 데이터를 지우면 사라집니다.
- 새 계정에는 스타터 덱 4개(쥬비 스웜, 채소 러시, 수인 트라이벌, 마녀 스펠슬링어)가 들어 있습니다.
- 언어는 한국어만 지원합니다.
- 처음 로딩이 조금 걸릴 수 있습니다.

## 알아 둘 점

- **온라인 대전**은 Unity Gaming Services(Lobby, Relay)를 씁니다. Unity 대시보드에서 이 프로젝트에 Lobby와 Relay가 켜져 있어야 브라우저에서도 동작합니다. AI 대전은 이것과 무관합니다.
- **로컬 계정 비밀번호**: 브라우저에서는 로그인할 때 화면이 멈추지 않도록 비밀번호 해싱 횟수를 줄였습니다(웹 빌드만, 10만 회). 계정은 그 브라우저 안의 저장만 보호합니다.
- **카드 이름·그림**: 원작(트릭컬) 캐릭터 이름과 그림을 쓰고 있다면 공개 배포 전에 팬 게임 정책이나 권리 관계를 확인하세요. 지금처럼 Restricted로 소수에게 공유하는 테스트라면 위험이 작습니다.
