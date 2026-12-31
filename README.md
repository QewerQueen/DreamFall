# DreamFall

Самостоятельный средневековый проект на базе Space Station 14. Базовая ревизия Space Wizards — a705b63b14f66956f548704dcce314d8b020093f. Используется закреплённый официальный RobustToolbox. Исходные файлы Crystall Edge и Amberfall в сборку не входят.

## Как запустить Эшфорд

На Windows из корня проекта запустите `run-dreamfall.bat`. Дождитесь запуска сервера и откройте `run-dreamfall-client.bat`. Локальный сервер слушает только 127.0.0.1 на порту 1212. Публикация в хабе отключена. Профиль запуска оставляет обычные скрипты SS14 доступными.

В лобби выберите профессию из отдела Ashford и нажмите кнопку готовности. На подготовку даётся 30 секунд. При позднем входе можно выбрать свободное место. Для новых персонажей предусмотрена роль поселенца.

| Роль | Места | Начальные предметы и параметры |
|---|---|---|
| Поселенец | Без ограничения | Хлеб и факел |
| Стражник | 4 | Кинжал, щит, клинки 2 и выносливость 13 |
| Лекарь | 2 | Марля, набор лечения и выносливость 12 |
| Кузнец | 2 | Кирка, сталь и сила 14 |

### Ориентиры

Игроки начинают у перекрёстка. С северо-запада находится таверна с лестницей на чердак. На чердаке есть два проёма прямо над полом таверны. На северо-востоке стоят кровати лечебницы, на юго-западе находится караульная, а на юго-востоке кузница со спуском в шахту.

В шахте уголь находится на севере, железная руда на юге. Возьмите кирку и разбейте жилу. В кузнице последовательно примените к горну уголь, железную руду и полученную сталь. За один раз расходуется одна единица материала. Одного угля хватает на две операции. Предмет появляется на месте горна. Для пробы рядом с горном лежат уголь и железная руда.

Эшфорд создаётся при загрузке карты `DreamFallAshford` из [шаблона](Resources/Maps/_DreamFall/ashford.yml) и [описания построек](Content.Server/_DreamFall/World/AshfordSystem.cs). Шаблон основан на карте SS14 `Resources/Maps/Test/empty.yml`. Поселение и шахта обновляются с началом нового раунда. Спрайты и часть предметов пока взяты из базовой SS14.

## Еда и лечение

К северу от площади вдоль дороги к лечебнице стоят пять грядок. Рядом лежат семена пшеницы, картофеля, моркови и томатов. Воду можно набрать ведром из бака.

В таверне и на площади есть очаги. Возьмите тесто, сырое мясо, курятину, котлету, яйцо или картофель и примените к очагу. Через шесть секунд заберите блюдо. Одна доска добавляет топлива на три блюда. В контекстном меню очага можно посмотреть запас топлива и время до готовности.

Возьмите кинжал и откройте его контекстное меню правой кнопкой мыши. В разделе «Зона удара» выберите голову, туловище, руки или ноги. Чтобы проверить порезы и травмы ног, откройте контекстное меню раненого рядом с собой.

## Как попасть на учебную площадку

На Windows запустите `runserver.bat` и `runclient.bat` из корня DreamFall. Подключитесь к локальному серверу и войдите в игру за персонажа. На сервере остаётся стандартный режим SS14. Площадка создаётся отдельно.

1. Откройте консоль клавишей F3. С правами Mapping выполните `dfdemo`. В консоли появятся две команды `tp` с действующими номерами карт. Для перемещения нужны права на `tp`.
2. Выполните выведенную команду для чердака. На полу лежат два кинжала. Второй игрок может попасть на тот же чердак по тому же номеру карты.
3. На западе находится лестница. Сойдите с площадки внизу и зайдите снова, чтобы вернуться. На востоке два проёма над двором. Падение наносит урон. Внизу есть марля и набор для лечения физических травм.
4. Повторный вызов `dfdemo` возвращает номера этих же карт, пока обе сетки существуют. Команда не переносит игроков сама.

## Точный удар и травмы

Введите `dfcombat` за персонажа с кровеносной системой. Команда без параметров показывает навык, параметры и травмы текущего тела. С параметром она выбирает зону для следующих одиночных ударов кинжалом DreamFall.

| Команда | Эффект попадания |
|---|---|
| `dfcombat head` | Дополнительная потеря выносливости у цели |
| `dfcombat torso` | Меньшая потеря выносливости, начальный выбор |
| `dfcombat arms` | Ослабляет последующие удары цели оружием DreamFall |
| `dfcombat legs` | Замедляет движение цели |

Каждые пять успешных порезов дают один уровень владения клинком, до пяти уровней. Каждый уровень даёт 4% базового урона. Сила и выносливость по умолчанию равны 10. Сила влияет на урон, выносливость смягчает потерю запаса сил при ударах в голову и туловище. Параметры хранятся на теле в рамках раунда. Кровотечение обрабатывает штатная система SS14. Лечение порезов пропорционально уменьшает местные повреждения. При накоплении 20 единиц травмы ног от падений появляется перелом со штрафом скорости 45%. Лечение тупого урона снижает эту травму.

Это упрощённая модель из четырёх зон. Она не разделяет левую и правую стороны и не моделирует отдельные кости.

## Парирование

Для ручного теста выдайте персонажу DreamFallParryingDagger через меню создания объектов. Возьмите кинжал в активную руку, дождитесь готовности оружия и включите боевой режим. Попросите второго персонажа нанести одиночный лёгкий удар в ближнем бою. При парировании урон не проходит, появляется сообщение, тратится выносливость, а оружие уходит на перезарядку. Базовая стоимость составляет 18 единиц, восстановление занимает 0,8 секунды. Удар по площади обходит эту защиту.

Проверьте тот же сценарий с обычным CombatKnife и с выключенным боевым режимом. В обоих случаях удар должен пройти. Значения для настройки лежат в [прототипе](Resources/Prototypes/_DreamFall/Weapons/parrying_dagger.yml).

## Прототип лестниц

Разместите по одной DreamFallStairs на двух загруженных картах. С правами Mapping выполните в консоли сервера `dfstairs 101 102`, заменив числа сетевыми ID лестниц. Зайдите на площадку, сойдите с неё и зайдите снова для обратного перехода. Проверяйте на свободных клетках. Удаление одной площадки разрывает связь.

Это эксперимент с переходом через штатную систему Portal. Он не добавляет обзор сквозь проёмы, высоту падения и маршруты NPC. Перетаскивание при переходе прерывается. Связь следует проверять заново после перезагрузки карт.

## Проёмы и вертикальные связи

Команда `dfbelow 101 102` принимает сетевые ID **сеток**, верхней и нижней соответственно. Они должны принадлежать разным картам. Связь однозначна и существует до удаления сетки. При настройке нескольких этажей повторите команду для каждой пары соседних сеток. Сетки используют одинаковые локальные координаты тайлов.

На верхнем этаже поставьте `DreamFallOpening` поверх тайла. Нужна гравитация. На соответствующей клетке внизу должен быть пол. Цепочка проёмов заканчивается на первом этаже без проёма. При отсутствии связанного пола или блокирующей стене падение отменяется. Базовый урон составляет 12 единиц за этаж и применяется один раз при приземлении.

Клиент получает тип и вариант нижнего тайла и глубину. Текстура пола темнеет с глубиной. Содержимое комнат, персонажи, свет и предметы через проём пока не видны. Падение реализовано как мгновенный переход. Межэтажной навигации NPC пока нет.

## Проверка проекта

Требуется .NET SDK 10. Из корня репозитория выполните следующие команды в PowerShell.

```powershell
git submodule update --init --recursive
dotnet test Content.IntegrationTests/Content.IntegrationTests.csproj --filter 'FullyQualifiedName~DreamFallStairsTest|FullyQualifiedName~DreamFallParryTest|FullyQualifiedName~DreamFallFloorTest|FullyQualifiedName~DreamFallWorldTest'
```

## Происхождение кода

Новые механики разрабатываются отдельно в каталогах _DreamFall. Для сторонних материалов проверяйте условия каждого файла и сохраняйте уведомления об авторстве. Лицензии ресурсов могут отличаться от лицензии кода.

---

## Документация исходной SS14

<div class="header" align="center">  
<img alt="Space Station 14" width="880" height="300" src="https://raw.githubusercontent.com/space-wizards/asset-dump/de329a7898bb716b9d5ba9a0cd07f38e61f1ed05/github-logo.svg">  
</div>

Space Station 14 is a remake of SS13 that runs on [Robust Toolbox](https://github.com/space-wizards/RobustToolbox), our homegrown engine written in C#.

This is the primary repo for Space Station 14. To prevent people forking RobustToolbox, a "content" pack is loaded by the client and server. This content pack contains everything needed to play the game on one specific server.

If you want to host or create content for SS14, this is the repo you need. It contains both RobustToolbox and the content pack for development of new content packs.

## Links

<div class="header" align="center">  

[Website](https://spacestation14.com/) | [Discord](https://discord.ss14.io/) | [Forum](https://forum.spacestation14.com/) | [Mastodon](https://mastodon.gamedev.place/@spacestation14) | [Patreon](https://www.patreon.com/spacestation14) | [Steam](https://store.steampowered.com/app/1255460/Space_Station_14/) | [Standalone Download](https://spacestation14.com/about/nightlies/)  

</div>

## Documentation/Wiki

Our [docs site](https://docs.spacestation14.com/) has documentation on SS14's content, engine, game design, and more.  
Additionally, see these resources for license and attribution information:  
- [Robust Generic Attribution](https://docs.spacestation14.com/en/specifications/robust-generic-attribution.html)  
- [Robust Station Image](https://docs.spacestation14.com/en/specifications/robust-station-image.html)

We also have lots of resources for new contributors to the project.

## Contributing

We are happy to accept contributions from anybody. Get in Discord if you want to help. We've got a [list of issues](https://github.com/space-wizards/space-station-14-content/issues) that need to be done and anybody can pick them up. Don't be afraid to ask for help either!  
Just make sure your changes and pull requests are in accordance with the [contribution guidelines](https://docs.spacestation14.com/en/general-development/codebase-info/pull-request-guidelines.html).

We are not currently accepting translations of the game on our main repository. If you would like to translate the game into another language, consider creating a fork or contributing to a fork.

## AI-generated contributions disclaimer
This project does not accept low-effort or wholesale AI-generated contributions. Examples include, but are not limited to:

- Any code (including yaml) generated by tools like GitHub Copilot, ChatGPT, or similar.
- AI-created artwork, sound files, or other assets.
- Auto-generated documentation, issue reports or pull request descriptions.

Exceptions to this are simple tools like Rider's single-line completion feature.

## Building

1. Clone this repo:
```shell
git clone https://github.com/space-wizards/space-station-14.git
```
2. Go to the project folder and run `RUN_THIS.py` to initialize the submodules and load the engine:
```shell
cd space-station-14
python RUN_THIS.py
```
3. Compile the solution:  

Build the server using `dotnet build`.

[More detailed instructions on building the project.](https://docs.spacestation14.com/en/general-development/setup.html)

## License

All code for the content repository is licensed under the [MIT license](https://github.com/space-wizards/space-station-14/blob/master/LICENSE.TXT).  

Most assets are licensed under [CC-BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) unless stated otherwise. Assets have their license and copyright specified in the metadata file. For example, see the [metadata for a crowbar](https://github.com/space-wizards/space-station-14/blob/master/Resources/Textures/Objects/Tools/crowbar.rsi/meta.json).  

> [!NOTE]
> Some assets are licensed under the non-commercial [CC-BY-NC-SA 3.0](https://creativecommons.org/licenses/by-nc-sa/3.0/) or similar non-commercial licenses and will need to be removed if you wish to use this project commercially.
