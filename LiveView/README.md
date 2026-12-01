# Podgląd na żywo (LiveView)

`server.cmd` w katalogu projektu: uruchamia Unity Editor z projektem (jeśli nie działa) i otwiera http://localhost:8787.
Serwer HTTP siedzi w Editorze: `Assets/_Project/Game/Editor/LiveView/` (start przy wczytaniu edytora, nie w batchmode, `HNS_LIVEVIEW=0` wyłącza).

## Strona
- Lewy panel: mapy (`Assets/_Project/Game/Scenes/*.unity`, otwierane tylko do podglądu, nigdy nie zapisywane) i modele (`LiveViewModels.cs`, nowy model = jedna linijka).
- PPM + mysz rozglądanie, WASD lot, Q/E dół/góra, Shift szybciej, kółko prędkość, H start kamery, F podleć do zaznaczonego, R przeładuj.
- LPM zaznacza element (raycast po trójkątach meshy), lista rodziców pozwala zaznaczyć większą całość, komentarz + "Zapisz znacznik".

## Dla Claude
- Znaczniki: `LiveView/marks/marks.jsonl` (jeden JSON w linii: id, target, path, material, point, kamera px/py/pz/yaw/pitch/fov, comment, status, reply) + zrzut `LiveView/marks/<id>.jpg` z czerwonym kółkiem.
- Odpowiedź / status: edytować pola `reply` i `status` (`nowe`, `w trakcie`, `zrobione`) w marks.jsonl - strona odświeża co 2 s.
- Podgląd z dowolnej kamery: `curl "http://localhost:8787/frame.jpg?px=..&py=..&pz=..&yaw=..&pitch=..&fov=60&w=1280&h=720" -o x.jpg`
- `POST /open?id=scene:<ścieżka>` / `model:<id>`, `POST /reload`, `GET /status`, `GET /targets`, `GET /pick?<kamera>&x=0.5&y=0.5`.
- Po zmianie kodu Unity sam rekompiluje (gdy okno edytora dostanie fokus albo przez `unity command`), model buduje się od nowa, scena wczytuje się ponownie gdy zmieni się plik .unity.
- Gdy Editor jest otwarty, batchmode na tym projekcie nie ruszy - buildy przez otwarty edytor.
