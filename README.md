# MOAVI Desk Client (Windows)

<img src="docs/moavi.svg" alt="" height="48" align="left">

> **MOAVI Desk는 100% 무료 오픈소스로 배포됩니다.** 이 클라이언트는 MIT, 서버(콘솔 · 엔진)는 AGPL-3.0입니다.

MOAVI Desk 사용자가 설치해 쓰는 Windows 클라이언트입니다. 브라우저 없이 내 데스크톱을 **프로그램 안의 원격 창**으로
엽니다(RDP 우선, SPICE · VNC도 가능). (주)매커스시스템즈 MOAVI Desk 서버에 붙습니다.

최신 버전: [v1.1.15](https://github.com/dskim1979/moavi-desk/releases/latest) — 한 릴리스에 Windows 설치 파일(MSI) · 실행 파일(exe),
macOS(`.dmg`, Apple 칩 · Intel), Android(APK)가 함께 있습니다. macOS · Android는 [docs/macos-android.md](docs/macos-android.md).

![내 데스크톱](docs/main.png)

| 로그인 | 설정 · 서버 | 설정 · RDP |
|---|---|---|
| ![로그인](docs/login.png) | ![설정](docs/settings.png) | ![RDP 설정](docs/settings-rdp.png) |

## 하는 일

### 로그인
- 사용자 이름과 비밀번호만 입력합니다. 서버 주소는 화면에 나오지 않고, 서버 연결 상태(연결됨 / 연결할 수 없음 /
  설정 안 됨)를 15초마다 확인해 보여 줍니다. 계정이 OTP를 쓰면 OTP 칸이 열립니다.
- 비밀번호 저장(이 Windows 사용자만 풀 수 있게 암호화)과 자동 로그인을 고를 수 있습니다. 실습실 PC · 키오스크에서는 꺼집니다.
- 설정(톱니바퀴)에서 서버 주소 · 포트 · HTTPS를 정하고 **접속 테스트**로 응답 시간을 확인한 뒤 저장합니다.

### 내 데스크톱 (작업 공간)
- 배정된 데스크톱을 타일로 보여 줍니다. 켜진 Windows 데스크톱은 **화면 섬네일**(20초마다)과 로그인한 사용자가
  보이고, 화면이 꺼져 있으면 "화면 꺼짐"으로 표시합니다(섬네일은 풀 정책으로 끌 수 있음).
- 왼쪽: 모든 데스크톱 · 즐겨찾기 · 실행 중 · 최근 사용, **대여 중**인 카드 · USB 장치와 반납 시각, 바로 가기(웹 포털, 원격 지원).
- 오른쪽 정보 패널: 고른 데스크톱의 큰 화면, OS · 풀 · 사양 · 접속 방식 · 로그인 · 최근 접속 · 클립보드,
  공유 폴더 경로(복사 버튼), **장치** 체크박스, 접속과 전원 버튼(풀 정책이 허용할 때만).
- 관리자 공지가 위쪽 알림 줄에 나옵니다. 검색, 정렬(이름순 · 최근 접속순)이 있습니다.
- 오른쪽 위에 로그인한 사용자가 웹 포털처럼 보입니다(강조색 동그라미 안의 이름 앞 글자와 상자 안의 이름). 누르면 사용자 메뉴(로그아웃 등)가 열립니다.

### 접속
- 기본은 자동 — 풀이 허용한 RDP → SPICE → VNC 중 첫 번째. 접속 버튼 옆 ▾에서 바꿀 수 있습니다.
- **RDP는 MOAVI Desk 창 안에서 엽니다.** Windows 원격 데스크톱 연결(mstsc)을 따로 띄우지 않습니다.
  - Windows의 원격 데스크톱 구성 요소(mstsc와 같은 엔진)를 써서 회선에 맞게 UDP · H.264/AVC를 고릅니다.
  - 접속을 누르면 창이 바로 뜨고("연결하는 중"), 전체 화면 설정이면 화면을 가득 채운 뒤 연결되면 전체 화면이 됩니다.
  - 위쪽 막대: **장치**(드라이브 · USB · 플러그 앤 플레이 장치를 접속 중에 켜고 끄기, 프린터 · 클립보드 상태),
    Ctrl+Alt+Del, 전체 화면, 연결 끊기.
  - 풀이 "장치 연결 방식"이면 MOAVI 서버의 RD 게이트웨이를 거칩니다. 게이트웨이 토큰도 창 안에서 처리합니다.
  - **처음 접속에도 인증서 경고가 없습니다.** 서버가 데스크톱 안에서 RDP 인증서를 읽어 그 SHA-256을 접속 응답에 넣고,
    클라이언트가 접속 직전에 Windows가 "이 컴퓨터에 대한 연결을 다시 묻지 않음"으로 저장하는 자리
    (`HKCU\Software\Microsoft\Terminal Server Client\Servers\<주소>\CertHash`)에 넣어 둡니다. 인증서 검사를 끄는 것이 아니라서,
    데스크톱 인증서가 바뀌면 경고가 다시 뜹니다(1.1.8부터, 서버 엔진도 같이 업데이트).
  - **게이트웨이 인증서는 처음 한 번만 신뢰합니다.** 게이트웨이 터널은 Windows의 신뢰 목록만 보기 때문에, 서버가 자체 서명
    인증서를 쓰면(사내 시험 서버 등) 접속 전에 그 인증서를 이 Windows 사용자의 신뢰 루트(`CurrentUser\Root`)에 넣습니다.
    Windows가 지문을 보여 주며 한 번 묻고, 그 뒤로는 묻지 않습니다. 서버 주소가 바뀌거나 인증서가 재발급되면 새것을 넣고
    클라이언트가 넣었던 옛것만 지웁니다(`%LOCALAPPDATA%\MOAVI Desk\gateway-roots.txt`에 기록). 서버 인증서를 SHA-256으로
    고정했으면 그 값과 같은 인증서만 넣습니다(1.1.13부터).
  - **접속에 실패하면 이유를 보여 줍니다.** 창 위쪽 줄에 "연결하지 못했습니다 · 이유 — 할 일"과 오류 코드(예: 0x3000005)가 나오고,
    Windows의 자세한 설명은 마우스를 올리면 보입니다. 게이트웨이 인증서를 신뢰하지 않아 끊긴 경우에는 **인증서 신뢰** 버튼이 나옵니다(1.1.12부터).
  - RDP 서버가 없는 Linux 데스크톱(엔진이 `NO_RDP`)이나 주소가 아직 없으면 다음 방식(SPICE)으로 엽니다.
- **Windows 자동 로그인**: 풀이 자동 로그인을 쓰면 Windows 로그인 화면 없이 바로 바탕 화면으로 들어갑니다.
  데스크톱을 고르는 순간 로그인을 미리 준비해 접속이 빨라집니다.
- **장치 고르기**: 정보 패널의 USB 장치 · 드라이브 · 프린터 체크박스로 데스크톱마다 넘길 것을 정합니다(다음 접속부터).
  풀 정책이 허용하지 않는 항목은 꺼진 채로 보입니다. RemoteFX USB(특수 USB 장치를 통째로 넘기기)는 창 안 RDP에서는 되지 않고,
  USB 메모리 · 디스크는 드라이브로, 휴대폰 · 카메라는 플러그 앤 플레이 장치로 넘어갑니다.
- SPICE: 엔진이 준 `.vv` 파일로 remote-viewer를 엽니다. USB, 오디오, 다중 모니터를 쓸 수 있습니다.
- VNC: 엔진의 콘솔 웹소켓을 로컬 TCP 포트로 이어 주고(브리지), remote-viewer가 그 포트에 붙습니다.
- 창을 닫으면 세션이 끝납니다(`/api/vlab/sessions/<id>/end`).

### 설정
- 서버 · 일반(언어, 배경 사진 — 기본 제공 사진 또는 내 사진) · **RDP**(색 깊이, 소리, 마이크, 화면 배율, 네트워크) ·
  LAB · 키오스크 · 정보. 드라이브 · 프린터 · 클립보드 · USB는 풀 정책을 따릅니다.

### 실습실 PC와 에이전트
- **LAB PC**: 설정에 단말 키(`mdt_…`, 관리자 콘솔 → 단말 관리)를 넣으면, 로그인하자마자 그 실습실의
  현재 수업 데스크톱이 전체 화면으로 열립니다. 창을 닫으면 로그아웃되어 다음 사람이 씁니다.
  키오스크 모드(전체 화면, 종료 시 관리자 비밀번호)와 함께 쓰고, 단말은 MAC으로 등록됩니다.
- **MOAVI Desk 에이전트**: MSI가 클라이언트와 함께 Windows 서비스 "MOAVI Desk Agent"(`moavi-desk.exe --agent`,
  LocalSystem, 자동 시작)를 설치합니다. 등록 코드를 넣어 설치한 실습실 PC는 켜지자마자(아무도 로그인하지 않아도, 클라이언트를
  열지 않아도) 관리 콘솔 [LAB > 단말 관리]에 승인 대기로 올라가고, 2분마다 하트비트(컴퓨터 이름, 기본 경로 NIC의 MAC, IP, OS,
  클라이언트 · 에이전트 버전, Windows 로그인 유무)를 보냅니다. 관리자가 승인하면 다음 하트비트에 키오스크 키를 한 번 받아
  저장하고, 클라이언트(키오스크 모드)가 그 키를 씁니다. 코드가 없는 PC(개인 PC)에서는 에이전트가 아무것도 하지 않습니다.

### 그 밖에
- **업데이트 알림 · 설치**: 시작할 때와 6시간마다 MOAVI 서버(`/api/vlab/client/update`)에 새 버전을 묻고, 새 버전이면 위쪽 알림의
  '바뀐 내용 · 설치'에서 릴리스 노트를 보고 설치합니다(Windows는 MSI를 받아 설치, macOS · Android는 맞는 설치 파일을 엶).
  사용자 메뉴의 '업데이트 확인'으로 바로 물을 수도 있습니다. 서버는 GitHub 릴리스를 하루 한 번 읽으므로, 막 나온 버전은
  관리 콘솔 › 설정 › 업데이트의 '지금 확인' 뒤에 보입니다. 최소 버전보다 낮으면 로그인을 막고 설치를 안내합니다.
- **원격지원 요청**: 화이트라벨의 지원 URL, 없으면 https://support.makussystems.co.kr/ 을 엽니다.
- 한국어와 영어. 설정 파일은 아래를 보세요.

## 설정 파일

| 파일 | 누가 쓰나 | 내용 |
|---|---|---|
| `%USERPROFILE%\.moavi-desk\config` | 사용자(설정 창) | 사용자 자신의 설정 (YAML) |
| `%ProgramData%\MOAVI Desk\config` | 설치 프로그램(SYSTEM). 사용자는 읽기만 | PC 공용 설정: `server-url`, `server-cert-sha256`, `kiosk`, `kiosk-admin-password-hash` 등 |
| `%ProgramData%\MOAVI Desk\agent` | 설치 프로그램 · 에이전트(SYSTEM). 관리자 · SYSTEM만 읽음 | 등록 코드, 에이전트 토큰 |
| `%ProgramData%\MOAVI Desk\terminal` | 에이전트(SYSTEM). 사용자는 읽기만 | 받은 키오스크 키, 단말 상태(승인 대기 · 승인 · 거절), LAB, 마지막 연결, 문제 |
| `%ProgramData%\MOAVI Desk\setup.log`, `agent.log` | 설치 프로그램, 에이전트 | 무엇을 썼는지, 등록 · 키 수신 · 오류 (값은 남기지 않음) |

읽는 순서(뒤가 앞을 덮음): 기본값 → 사용자 설정 → PC 공용 설정 → `terminal`의 키오스크 키.
공용 설정 · `terminal`이 정한 항목은 설정 창에서 흐리게 잠기고 사용자 파일에 저장되지 않습니다.
공용 설정이 `kiosk: true`이면 그 PC는 키오스크 모드로 고정되고, `kiosk-admin-password-hash`가 있으면 설정 열기와 종료에 그 비밀번호가 필요합니다.
`server-cert-sha256`(사설 인증서의 SHA-256 지문)이 있으면 클라이언트와 에이전트는 그 인증서만 믿고, 없으면 보통의 인증서 검증을 합니다.
공용 설정 파일이 없으면 예전과 똑같이 사용자 설정만 씁니다.

## 빌드

```
dotnet build src/MoaviDesk/MoaviDesk.csproj -c Release
dotnet publish src/MoaviDesk/MoaviDesk.csproj -c Release -r win-x64
```

.NET 10 SDK가 필요합니다. 결과물은 `moavi-desk.exe` 한 파일입니다.

## 설치 프로그램 (MSI)

`installer/`에 WiX 6 프로젝트(`MoaviDesk.Installer.wixproj`, SDK 스타일이라 `dotnet build`로 빌드)가 있습니다.

```
powershell -ExecutionPolicy Bypass -File installer/build.ps1
powershell -ExecutionPolicy Bypass -File installer/build.ps1 -VirtViewerMsi virt-viewer-x64-11.0-1.0.msi -Version 1.1.2
```

`build.ps1`은 `moavi-desk.exe`를 게시(`artifacts/publish/win-x64`)하고 MSI(`artifacts/msi/MOAVI-Desk-<버전>-x64.msi`)를 만듭니다.

- 이름 MOAVI Desk, 제조사 (주)매커스시스템즈, 컴퓨터 전체 설치(per-machine), 한국어 설치 화면.
- `C:\Program Files\MOAVI Desk\moavi-desk.exe`(self-contained라 .NET 설치가 필요 없음), 시작 메뉴 바로 가기,
  LICENSE.md와 3rd-party-licenses.md. 새 버전 MSI는 이전 버전을 자동으로 바꿉니다(MajorUpgrade).
- `-VirtViewerMsi`를 주면 virt-viewer MSI를 관리 설치(`msiexec /a`)로 풀어 `<설치 폴더>\virt-viewer\`
  (`bin\remote-viewer.exe` 등)에 별도 기능(feature)으로 넣습니다. 클라이언트(`Services/Viewer.cs`의
  `FindViewer`)는 이 위치를 가장 먼저 찾고, 없으면 `C:\Program Files\VirtViewer*`를 찾습니다.
  주지 않으면 virt-viewer 없이 만들어지며, 이때는 사용자가 virt-viewer를 따로 설치해야 합니다.

### 실습실 PC에 설치하는 세 가지 방법

어느 방법이든 PC → 서버 **443(HTTPS)** 하나만 열면 됩니다(에이전트 등록 · 하트비트, MSI 받기, 접속 모두 같은 포트).
등록 코드 없이는 어떤 PC도 단말로 올라가지 않고, 승인은 관리자가 합니다.

1. **포털에서 설치 파일 받기 (가장 쉬움, 관리자가 아니어도 됨)**: 관리자가 플랫폼 설정 > 클라이언트에서 MSI를 올리고
   "실습실 PC로 설치"를 켜고 볼 수 있는 역할(예: 조교)을 정해 둡니다. 실습실 PC에서 포털에 로그인 → 상단 **[실습실 PC로 설치]**
   → LAB 고르기(모르면 비워 둠) → `moavi-desk-lab-install.cmd` 실행 → 관리자 권한 확인 한 번 → 끝. 파일은 서버에서 MSI를 HTTPS로
   받아 SHA-256을 확인하고 조용히 설치합니다. 파일 안의 토큰은 받은 사람 것이고 기본 24시간 · 1대입니다.
2. **관리자가 만든 등록 코드로 설치 파일 받기**: [LAB > 단말 관리 > 등록 코드 만들기] → **이 코드로 설치 파일 받기**. 같은 파일을
   여러 PC에서 실행합니다(코드의 PC 수 한도 · 기한까지).
3. **명령 줄 · 배포 도구 (GPO · SCCM · Intune · PDQ)**:
   ```
   msiexec /i MOAVI-Desk-1.1.2-x64.msi /qn SERVER=desk.example.com PORT=443 HTTPS=1 KIOSK=1 ENROLL_CODE=MDE-XXXX-XXXX-XXXX
   ```
   또는 MSI와 같은 폴더에 `moavi-desk-enroll.json`을 두고 MSI를 실행합니다(명령 줄 값이 파일보다 앞섬):
   ```json
   {"server": "desk.example.com", "port": 443, "https": true, "enroll_code": "MDE-XXXX-XXXX-XXXX", "kiosk": true}
   ```

| MSI 속성 | 뜻 |
|---|---|
| `SERVER` | 엔진(콘솔) 주소. IP, 도메인, `host:port` 또는 `https://…` |
| `PORT` | 포트 (없으면 주소의 포트, 그것도 없으면 443/80) |
| `HTTPS` | `1`(기본) 또는 `0` |
| `KIOSK` | `1`이면 키오스크 모드(전체 화면, 설정 · 종료에 관리자 비밀번호) |
| `ENROLL_CODE` / `ENROLL_TOKEN` | 등록 코드(같은 뜻). 에이전트가 이 코드로 PC를 등록 |
| `SERVER_CERT_SHA256` | 사설 인증서의 SHA-256 지문(16진수 64자). 이 인증서만 믿음 |
| `KIOSK_PASSWORD_HASH` | 키오스크 관리자 비밀번호의 해시(`반복.솔트.해시`). 콘솔의 설치 명령 창이 만들어 줌 |

- 설치 프로그램은 파일을 넣은 뒤 `moavi-desk.exe --machine-config …`를 SYSTEM으로 실행해 공용 설정을 쓰고(값이 잘못되면 설치가
  되돌려지고 이유는 `setup.log`에), 그다음 에이전트 서비스를 등록 · 시작합니다. 업그레이드 때는 서비스를 멈췄다 다시 시작하고,
  제거하면 서비스와 `%ProgramData%\MOAVI Desk`를 지웁니다(업그레이드 중의 제거는 빼고).
- 준 속성만 바뀝니다. 속성 없이 새 버전을 설치(업그레이드)하면 공용 설정 · 코드 · 받은 키는 그대로입니다.
- 이미 키를 받은 PC는 코드로 다시 설치해도 다시 등록하지 않습니다. 다시 등록하려면 `%ProgramData%\MOAVI Desk\terminal`을 지운 뒤
  다시 설치합니다. 관리자가 콘솔에서 단말을 지우면 에이전트는 키를 버리고, 코드가 아직 쓸 수 있으면 다시 등록합니다.
  관리자가 **거절**하면 에이전트는 토큰과 코드를 버리고 멈춥니다.
- 에이전트 흐름: `POST /api/vlab/terminals/enroll {mac, name, code, info}` → 에이전트 토큰을 `agent`에 저장 → 2분마다
  `POST /api/vlab/terminals/heartbeat`(`X-Agent-Token`) → 승인되면 응답에 키오스크 키가 한 번 실려 오고 `terminal`에 저장.
- 문제를 볼 때: `sc query MoaviDeskAgent`, `%ProgramData%\MOAVI Desk\agent.log`, 관리자 명령 프롬프트에서
  `"C:\Program Files\MOAVI Desk\moavi-desk.exe" --agent --console`(서비스를 멈추고 앞에서 돌려 보기).

### CI와 릴리스

버전은 마지막 자리만 올립니다(1.1.1 → 1.1.2 → …). 2026-11-28에 이전 릴리스(0.9.0 ~ 1.2.5)를 정리하고 1.1.1부터 다시 시작했습니다.

- `.github/workflows/ci.yml`: main에 push/PR 하면 Windows에서 빌드하고 `moavi-desk.exe`와 MSI(virt-viewer 없음)를
  아티팩트로 올립니다.
- `.github/workflows/release.yml`: `v*` 태그(예: `v1.1.8`)를 push 하면 virt-viewer MSI를 받아 넣은 MSI와 exe,
  macOS `.dmg`(arm64 · x64), Android APK를 만들어 OS별 설치 방법과 함께 한 GitHub 릴리스에 붙입니다. 다른 곳(WinGet, AUR 등)에는 올리지 않습니다. `VIRT_VIEWER_SHA256`은 아직 비어 있어
  받은 파일의 해시만 출력합니다. 첫 릴리스 때 확인한 해시로 고정하세요.

### 코드 서명 (아직 없음)

인증서(Microsoft Trusted Signing 또는 OV/EV)가 생기면 두 곳을 채웁니다.

- `installer/build.ps1`의 `Invoke-Sign`: `-Sign`을 주면 exe(게시 직후)와 MSI(빌드 직후)에 서명합니다. 지금은
  설정되지 않았다는 오류를 냅니다.
- `installer/MoaviDesk.Installer.wixproj`의 `SignOutput`과 `SignMsi` 타깃: WiX가 MSI를 만들 때 서명하려면 여기에
  `signtool sign /fd sha256 /tr <타임스탬프 URL> /td sha256 ...`를 넣습니다.

서명 전에는 exe와 MSI를 실행할 때 SmartScreen 경고가 뜹니다.

### 함께 설치하는 프로그램과 라이선스

| 구성 요소 | 받는 곳 | 라이선스 | MSI에 넣는 방법 |
|---|---|---|---|
| virt-viewer 11.0 (remote-viewer) x64 | https://gitlab.com/virt-viewer/virt-viewer/-/releases/v11.0/downloads/virt-viewer-x64-11.0-1.0.msi (공식 Windows 설치 파일, 프로젝트: https://gitlab.com/virt-viewer/virt-viewer) | GPLv2 이상. 같이 들어 있는 GTK, GLib, spice-gtk, usbredir, libusb, GStreamer 등은 LGPL 및 기타 오픈소스 | 수정하지 않고 `virt-viewer\` 폴더에 별도 기능으로 설치. `virt-viewer\SOURCE.txt`(원본: `installer/virt-viewer/SOURCE.txt`)에 소스 위치와 서면 소스 제공 약속을 둠 |
| UsbDk 1.0.22 x64 | https://github.com/daynix/UsbDk/releases (`UsbDk_1.0.22_x64.msi`) | Apache-2.0 | 넣지 않음. 드라이버라 별도 MSI로 설치해야 하며, SPICE USB 리디렉션을 쓰는 PC에만 필요 |

- MOAVI Desk는 remote-viewer를 별도 프로세스로 실행만 하고 링크하지 않습니다. 그래서 GPL/LGPL 구성 요소는
  "함께 배포되는 별개의 프로그램"으로 두고, 바이너리를 고치지 않으며, 소스를 얻는 방법(위 URL과 3년간 서면 요청 시
  제공)을 설치 폴더(`virt-viewer\SOURCE.txt`)와 설치 화면의 라이선스(`installer/License.rtf`)에 적습니다.
- virt-viewer 버전을 올리면 `release.yml`의 `VIRT_VIEWER_URL`/`VIRT_VIEWER_SHA256`과 `SOURCE.txt`의 버전, URL을 같이 바꿉니다.
- UsbDk를 한 번에 설치하려면 WiX Burn 번들(setup.exe: UsbDk MSI + MOAVI Desk MSI)이 필요합니다. 아직 만들지 않았습니다.

## 남은 일

- UsbDk를 같이 설치하는 Burn 번들(setup.exe).
- 코드 서명(위 참고).
- `VIRT_VIEWER_SHA256` 고정.
- 실제 클러스터에서 SPICE/VNC 접속 확인.
- 창 안 RDP에서 RemoteFX USB(특수 USB 장치 통째로 넘기기).
- 실제 실습실 PC에서 서비스 설치 · 설치 파일(install.cmd) · 무인 설치(`/qn`, GPO) · 자동 등록 · 키 전달 확인.

## 라이선스

MIT ([LICENSE.md](LICENSE.md)). 포함된 오픈소스 구성요소는 [3rd-party-licenses.md](3rd-party-licenses.md)에 있습니다.
