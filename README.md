# Avalonia Glass

뒤에 놓인 화면을 실제로 굴절시키는 유리 컨트롤과, 그 컨트롤로 만든 데모 앱입니다. Avalonia 12 와 .NET 10 을 씁니다.
애니메이션과 연출은 [liquid-glass](https://liquidglass.onemorethink.dev/) (React, MIT) 를 보고 Avalonia 와 Skia 로 다시 만들었습니다.

## 실행

```powershell
dotnet run --project AvaloniaGlass -c Release
```

## Windows x64 단일 파일 게시

```powershell
dotnet publish AvaloniaGlass/AvaloniaGlass.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

배포 파일은 `AvaloniaGlass/bin/Release/net10.0/win-x64/publish/AvaloniaGlass.exe`입니다.
Release 게시 시 앱과 네이티브 라이브러리의 PDB는 EXE와 게시 폴더에서 제외합니다.
디버깅할 때는 같은 빌드의 `AvaloniaGlass/bin/Release/net10.0/win-x64/` 폴더를 기호 경로로 지정하세요.

## 화면

| 화면 | 볼 것 |
| --- | --- |
| 홈 | 제목 위를 떠다니는 렌즈 (잡아서 옮길 수 있음), 밀어서 둘러보기 |
| 컴포넌트 | 단추, 작업 단추, 카드, 탭, 슬라이더, 스위치, 체크 박스, 배지, 계수기, 알림, 단추 묶음, 고르기, 펼침 메뉴, 메뉴, 팝오버, 찾기, 아코디언, 날짜 바퀴, 입력 칸, 대화 상자 |
| 아이콘 | 아이콘과 저마다의 움직임, 크기와 굵기 조절, 누르면 경로 데이터 복사 |

화면을 옮기거나 밝기를 바꾸면 누른 자리에서 물결이 번지며 새 화면이 드러납니다.

## 구조

| 위치 | 내용 |
| --- | --- |
| `Features/Motion` | 해석해로 푸는 감쇠 스프링과 프레임 루프 |
| `Features/Rendering` | 유리 셰이더와 화면 전환 물결 셰이더 (SkSL), 배경 사본 |
| `Views/CustomControls` | 컨트롤 |
| `Models/IconLibrary.cs` | 아이콘 경로와 움직임 |
| `Resources/Styles` | 색과 컨트롤 템플릿 |

## 컨트롤을 쓸 때

- 유리는 **자기보다 먼저 그려진 것**만 굴절시킵니다. 배경을 앞에, 유리를 뒤에 선언합니다.
- 뒤의 화면이 계속 움직이면 `IsLive="True"` 를 켭니다.
- 유리가 놓인 바닥색이 바뀌면 `GlassScene.Surface` 로 알려 줍니다. 자식에게 물려집니다.
- 투명 유리의 부모에 `Opacity` 애니메이션을 걸지 않습니다. 별도 레이어에 그려져 뒤의 화면을 읽지 못합니다.
- 다른 앱에서 쓸 때는 `Program.Configure` 의 `CompositionOptions` 설정도 함께 옮깁니다. 없으면 유리가 지난 프레임의 자기 모습을 되비출 수 있습니다.
- GPU 가속이 없는 환경에서는 많이 느립니다.

## 라이선스

가져온 값과 아이콘의 출처는 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) 에 있습니다.
