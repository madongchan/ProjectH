# Free SFX, background music and Korean fonts for a commercial mobile game (checked 23 December 2026)

"Verified" below means the page was opened on 2026-12-23. No files were downloaded, so file contents, sound quality, internal formats and glyph tables were not inspected. This is a reading of licence text, not legal advice.

## 1. Sound effects

### Takeaway
Use Kenney (CC0) for clicks, pops, coins and jingles, plus hand-picked CC0 files from OpenGameArt and Freesound for squeaks, cash register and game over. CC0 is the only group here that is also safe to commit to a public GitHub repo.

### Cited Findings

**Kenney (author: Kenney; CC0; price 0, donation optional)**
- Licence: "all game assets on the asset pages are public domain licensed (CC0). You're free to use them, even in commercial projects." / "Attribution is not required." Do not use the Kenney logo separately. — [Source](https://kenney.nl/support)
- Interface Sounds: 100 assets, released 11 Feb 2020, tags interface/click/button (buttons, pops) — [Source](https://kenney.nl/assets/interface-sounds)
- UI Audio: 50 assets, 7 Oct 2012, button/switch/click — [Source](https://kenney.nl/assets/ui-audio)
- Casino Audio: 50 assets, 28 Oct 2012, update 1.1 on 22 Jul 2024, tags foley/casino/card/dice/chip (chip clinks can serve as coins) — [Source](https://kenney.nl/assets/casino-audio)
- Impact Sounds: 130 assets, 19 Dec 2019 — [Source](https://kenney.nl/assets/impact-sounds)
- RPG Audio: 50 assets, 17 Mar 2014, foley — [Source](https://kenney.nl/assets/rpg-audio)
- Digital Audio: 60 assets, 9 Oct 2012 — [Source](https://kenney.nl/assets/digital-audio)
- Music Jingles: 85 assets, 17 Mar 2014 (short stingers: purchase, level up, game over) — [Source](https://kenney.nl/assets/music-jingles)

**OpenGameArt, each page shows "License(s): CC0"**
- "Coin sounds" by syncopika, 10 Jan 2015, coinsounds011015.ogg/.wav — [Source](https://opengameart.org/content/coin-sounds)
- "Pop sounds" by EZduzziteh, 3 Mar 2024, pop1.wav onward (merges) — [Source](https://opengameart.org/content/pop-sounds-0)
- "100 CC0 SFX" by rubberduck, 29 Jun 2018, zip 2.9 MB — [Source](https://opengameart.org/content/100-cc0-sfx)
- "80 CC0 creature SFX" by rubberduck, 1 Jul 2018, zip 1.9 MB, tagged monster/creature — [Source](https://opengameart.org/content/80-cc0-creature-sfx)
- "51 UI sound effects" by Kenney, 7 Oct 2012, UI_SFX_Set.zip — [Source](https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks)

**Freesound single files (each page links publicdomain/zero)**
- Squeaks: [Squeak004.wav by Xenonn](https://freesound.org/people/Xenonn/sounds/113109/), [squeak_01.wav by joedeshon](https://freesound.org/people/joedeshon/sounds/339184/)
- Purchase: [bell toy cash register ding.flac by kyles](https://freesound.org/people/kyles/sounds/453763/)
- Coins: [Coin_Misc_05 by Valenspire](https://freesound.org/people/Valenspire/sounds/699534/), [Coin Shower by Qvantor](https://freesound.org/people/Qvantor/sounds/878613/)
- Game over: [8-bit Game Over Sound/Tune by EVRetro](https://freesound.org/people/EVRetro/sounds/533034/)
- Freesound licences differ per file. CC0: "you can do pretty much what you want with the sound... but you can't claim you are the author!" BY: "you should always mention the original creators". BY-NC: "you can't earn any money with the piece of work you create!" (so exclude BY-NC in an ad-supported game) — [Source](https://freesound.org/help/faq/#licenses)
- Downloading from Freesound needs an account (general knowledge, not checked on the page today).

**Sonniss #GameAudioGDC bundle (licence v2.0, effective 27 August 2026)**
- "worldwide, non-exclusive, royalty-free license"; "personal and commercial projects without attribution"; games and apps are listed; modification allowed — [Source](https://sonniss.com/gdc-bundle-license/)
- Restriction: "Licensee may not distribute, publish, sub-license or otherwise supply the sound effects as sound effects to any other person", modified or not, including "project template" (so no raw files in a public repo) — [Source](https://sonniss.com/gdc-bundle-license/)
- AI training use is prohibited — [Source](https://sonniss.com/gdc-bundle-license/)

**Mixkit sound effects (Envato)**
- Allowed list includes "Video games" and "Commercial projects"; "You're permitted to download, copy, modify, distribute and publicly perform the Sound Effect Items on any web or social media platform, in podcasts and in video games"; "You can't redistribute the Item on its own, as stock, in a tool or template, or with source files." — [Source](https://mixkit.co/license/modal/sfxFree)

**Pixabay (also usable for SFX)**
- Free use, no attribution, modification allowed; prohibited: selling or distributing content "on a Standalone basis" — [Source](https://pixabay.com/service/license-summary/)
- Terms last updated 20 October 2026; content that is only filtered or resized still counts as Standalone — [Source](https://pixabay.com/service/terms/)

### Inferences
- CC0: commercial, ads, embedding, modification, no attribution, public repo all fine.
- Sonniss, Mixkit, Pixabay: fine inside the built game; keep raw files out of a public GitHub repo (use .gitignore).
- Sonniss bundles are very large professional libraries, probably more than a casual game needs.

### Gaps
- Kenney pack file format (believed OGG) and whether any pack contains animal squeaks or a true cash-register sound: not inspected.
- No dedicated hamster/small-animal squeak pack with verified licence found; the two Freesound files are not auditioned.
- OpenGameArt and Freesound authors are self-declared; the sites do not guarantee provenance.
- Sonniss current bundle contents not checked.

## 2. Background music

### Takeaway
Safest choice is CC0 loops from OpenGameArt. Do NOT use Mixkit music (its free music licence bans video games); avoid Pixabay music for anything shown in trailers unless you accept possible Content ID claims.

### Cited Findings

**OpenGameArt CC0 loops (pages show "License(s): CC0")**
- "Flowerbed Fields (Loop)" by Zane Little Music, 14 May 2023, WAV 37.4 MB / OGG 1.7 MB, chiptune — [Source](https://opengameart.org/content/flowerbed-fields-loop)
- "Two Simple Game Music Loops" by qubodup, 6 Apr 2025, menu loop + level loop, WAV/OGG — [Source](https://opengameart.org/content/two-simple-game-music-loops)
- "Happy Clappy Loop" by OwlishMedia, 8 Jul 2018, piano, WAV 6.2 MB — [Source](https://opengameart.org/content/happy-clappy-loop)
- "Happy Adventure (Loop)" by TinyWorlds, 4 Feb 2014, MP3 (MP3 padding can break seamless loops) — [Source](https://opengameart.org/content/happy-adventure-loop)
- "Pack of loopable game music" by obscure music, 25 May 2014, zip 33.8 MB; optional credit note "You can attribute me as Gichco" — [Source](https://opengameart.org/content/pack-of-loopable-game-music)

**incompetech (Kevin MacLeod)**
- Free option: "Creative Commons — Free. No charge. Requires that you credit the music." A paid Standard License removes credit — [Source](https://incompetech.com/music/royalty-free/licenses/)
- Games: "credits are placed on a 'Credits' screen found in the settings menu. If you expect your game to be streamed, email me and I'll try to whitelist the title." The licence is CC BY 4.0 — [Source](https://incompetech.com/music/royalty-free/faq.html)
- Content ID: claims can happen on videos, usually from missing credit; put "\"SongTitle\" by Kevin MacLeod" in the video description, then dispute; released within 72 hours — [Source](https://incompetech.com/music/royalty-free/youtube-contentid.html)

**Dylann Taylor, "Buzzy Bits" (itch.io, name your own price, updated days before check)**
- NOT CC0, although a search result claimed it: "This pack is free, but it isn't CC0." Standard License v3.0; "unlimited personal and commercial projects, including games and apps"; may ship inside a game "sold or free, as long as the music plays as part of the experience and isn't available to players as separate audio fi[les]"; credit optional; may not "Share, resell, sublicense, or redistribute the audio files" or register them in Content ID. No generative AI — [Source](https://dylanntaylor.itch.io/buzzy-bits)

**Foggy Sunrise, "Simple Music & SFX" (itch.io)**
- CC BY 4.0, commercial allowed with credit: 'Music: "Simple Music Pack" ... by Foggy Sunrise/Hannah Pugel'; includes loops, win/lose, error, click — [Source](https://foggysunrise.itch.io/simple)

**Pizza Doggy, "Cozy Tunes" (itch.io)**
- Page says "This music pack is free, but feel free to purchase it for a buck or two if you're planning of using it in a commercial project!"; status In development. No formal licence text found — treat as unclear — [Source](https://pizzadoggy.itch.io/cozy-tunes)

**Mixkit music: unusable**
- Stock Music Free License lists "Video Games" under Not Allowed: "You're not allowed to use them in CDs or DVDs, video games or tv or radio broadcast." — [Source](https://mixkit.co/license/modal/musicFree)

**Pixabay music**
- Content Licence allows commercial use without attribution, no Standalone distribution — [Source](https://pixabay.com/service/license-summary/)
- "some contributors or their distributors may choose to register their tracks with Content ID. This can result in automated claims even when the track is used legally." A claim "May affect monetisation, visibility, or regional availability" and is not a copyright strike — [Source](https://pixabay.com/service/faq/)

### Inferences
- For the developer's own trailer: CC0 tracks rarely draw claims, but a third party can wrongly register a CC0 track, so upload the trailer as unlisted first and check for claims.
- CC BY tracks work if there is an in-game Credits screen (also good place for font licences).
- Keep a small log per asset (URL, author, licence, date, screenshot).

### Gaps
- No track was listened to; "cute/cosy" fit and loop seamlessness rest on uploader descriptions.
- Pixabay dispute certificate steps seen only in third-party search summaries (unverified).
- Specific incompetech cosy tracks not picked. Sonniss not checked for music.

## 3. Korean fonts

### Takeaway
Cleanest: Jua (round, OFL) for UI and titles, Galmuri or Neo둥근모 for pixel style, Nanum/Pretendard for body text. All OFL; ship the copyright notice and licence text in the app. Avoid 온글잎 and Maplestory for TextMeshPro work because their terms bar modifying the font file.

### Cited Findings

**OFL rules that apply to all OFL fonts below**
- "use, study, copy, merge, embed, modify, redistribute, and sell modified and unmodified copies", not sold by itself; bundling with software allowed if "each copy contains the above copyright notice and this license" (text file, header or metadata) — [Source](https://www.woowahan.com/fonts/license)
- Games and mobile apps are named as acceptable; a font may be distributed without separate OFL text only when "embedded in a document or bundled within a program" — [Source](https://openfontlicense.org/ofl-faq/)
- Subsetting/removing glyphs "is considered modification. This is permitted by the OFL but would not normally allow the use of RFNs" (Reserved Font Names); format change is normally modification too (answered in web-font context) — [Source](https://openfontlicense.org/ofl-faq/)

**Jua (배달의민족 주아체), Woowa Brothers, 2014**
- Maker page offers OTF/TTF — [Source](https://www.woowahan.com/fonts)
- "자유롭게 수정·변경하여 영리적·비영리적 목적으로 개인 및 기업 사용자가 모두 사용"; usable range explicitly includes "게임 UI, 앱 UI"; only paid sale of the font file banned; OFL 1.1 with Reserved Font Names incl. "BM JUA_TTF, BM JUA_OTF" — [Source](https://www.woowahan.com/fonts/license)
- Same licence page covers 한나체/Air/Pro, 도현체, 연성체, 기랑해랑체, 을지로 series, 글림체, 꾸불림체 — [Source](https://www.woowahan.com/fonts/license)
- Google Fonts version: OFL, designer Woowahan Brothers, TTF, added 2018-02-24 — [Source](https://raw.githubusercontent.com/google/fonts/main/ofl/jua/METADATA.pb)
- Google CSS unicode-range includes ₩ (U+20A9) and digits, not fullwidth ￦ (U+FFE6) — [Source](https://fonts.googleapis.com/css2?family=Jua)

**Galmuri (갈무리), Lee Minseo / quiple**
- v2.40.4, 12 Jul 2026, release zip — [Source](https://github.com/quiple/galmuri/releases)
- SIL OFL 1.1, "Copyright © 2019–2025 Lee Minseo"; no Reserved Font Name in the header read — [Source](https://raw.githubusercontent.com/quiple/galmuri/HEAD/ofl.md)
- "모든 폰트가 한글 완성자 11,172자를 지원합니다." (maker's site) — [Source](https://galmuri.quiple.dev/). The README range table footnotes mention partial Hangul sets for some variant (2,780 / 4,358 in Adobe-KR) — [Source](https://github.com/quiple/galmuri). Conflicting/ambiguous; check the chosen size.
- Pixel sizes: Galmuri14 (15px), 11 (12px), 9 (10px), 7 (8px) — [Source](https://github.com/quiple/galmuri)

**Neo둥근모 (NeoDunggeunmo), Eunbin Jeong (Dalgona)**
- Release v1.601, 18 Mar 2026: TTF/WOFF/WOFF2 (site button still says v1.600) — [Source](https://github.com/neodgm/neodgm/releases)
- OFL 1.1, Reserved Font Names "Neo둥근모", "NeoDunggeunmo" and Code variants — [Source](https://github.com/neodgm/neodgm/blob/main/LICENSE.txt)
- README: free for commercial or non-commercial use anywhere within OFL terms — [Source](https://github.com/neodgm/neodgm)

**DungGeunMo (둥근모꼴 + Fixedsys), cactus**
- "원본과 동일한 퍼블릭 도메인 으로 재배포, 수정, 영리 목적 사용 등 걱정 없이 자유롭게 쓰면 됩니다." Original by 김중태; update 180823 set embedding to installable. The blog page footer carries a CC BY-NC-ND badge that applies to the post, apparently not the font — [Source](https://cactus.tistory.com/193)

**Nanum (네이버)**
- Free; commercial use except selling the font itself; "저작권 안내와 라이선스 전문을 포함해서 다른 소프트웨어와 번들하거나 재배포 또는 판매가 가능하고 자유롭게 수정, 재배포"; also covers 마루 부리 and 클로바 나눔손글씨 — [Source](https://help.naver.com/service/30016/contents/18088), [Source](https://hangeul.naver.com/font)
- OFL 1.1, Reserved Font Names include Nanum, NanumGothic etc. — [Source](https://raw.githubusercontent.com/google/fonts/main/ofl/nanumgothic/OFL.txt)

**Pretendard, Kil Hyung-jin (orioncactus)**
- v1.3.9, 5 Nov 2023; OFL 1.1, Reserved Font Name 'Pretendard' (plus Source, Inter, M PLUS 1) — [Source](https://github.com/orioncactus/pretendard)

**Cafe24 fonts (카페24; incl. 써라운드, 써라운드 에어, 동동, 쑥쑥)**
- Licence popup on the maker site: free, commercial use allowed, only paid sale of the font banned; "특정 프로그램의 임베드 등 사용범위 제한없이 자유롭게 이용"; "수정, 재배포가 가능하며 수정한 폰트에도 OFL(SIL Open Font License)을 적용하여야 합니다." Results may be used for Cafe24 promotion — [Source](https://fonts.cafe24.com/) (button "폰트 라이선스 안내")

**Maplestory font (넥슨코리아)**
- Free, use and distribute; "임의로 수정, 편집 등을 할 수 없으며 배포되는 형태 그대로 사용해야 합니다"; may be bundled or embedded together with the copyright notice; no selling; credit recommended — [Source](https://maplestory.nexon.com/Media/Font)

**온글잎 (Voyager X handwriting fonts)**
- Original-font licence table: UI (Web, App/SW) O; 임베딩 (HW, SW, web server) O; 폰트 수정 X; 폰트 배포 O; 폰트 판매 X. Images of works may be used for promotion — [Source](https://www.ownglyph.com/font) (link "온글잎 폰트 라이선스")
- Font-making service ended 24 Jul 2023 — [Source](https://www.ownglyph.com/notice)

**Other round/cute Google Fonts (Gaegu, Dongle, Do Hyeon, Gowun Dodum, Gamja Flower, Hi Melody, Single Day, Poor Story, Cute Font)**
- Google CSS ranges list ₩ and digits for all — [Source](https://fonts.googleapis.com/css2?family=Gaegu). OFL headers were read only for Gaegu and Dongle — [Source](https://github.com/google/fonts/tree/main/ofl)

**눈누** is an aggregator only; not used as licence evidence — [Source](https://noonnu.cc/)

### Inferences
- A TextMeshPro SDF atlas is a converted, subsetted rendering of the font. Under OFL, modification is allowed; to be safe with RFN fonts, do not name a modified font *file* with the reserved name (an internal Unity asset name not presented as a font is low risk, but no source rules on TMP atlases specifically).
- A dynamic TMP font asset that embeds the unmodified TTF avoids the subsetting question.
- Maplestory and 온글잎: a baked atlas could count as "editing/modifying"; ask the maker or skip.
- Public GitHub repo: OFL fonts fine if the OFL text and copyright go with them; DungGeunMo fine; Maplestory only unmodified with notice; 온글잎 permits file distribution but not modification; Cafe24 allows redistribution.
- Price/coin UI: use half-width ₩ (U+20A9) and include it plus digits and comma in the atlas; set a fallback font.
- Pixel fonts look crisp only at multiples of their native size; use point filtering / raster atlas.

### Gaps
- Actual glyph tables not inspected (no downloads). Google CSS unicode-range shows 11,172 Hangul for every family, but it may describe slicing ranges rather than real glyphs; Jua's true Hangul count is unverified (older BM fonts may have only 2,350 syllables). Test rare syllables in Unity.
- ₩ coverage unverified for Galmuri, Neo둥근모, DungGeunMo, Pretendard, Cafe24, Maplestory, 온글잎.
- Pretendard Hangul coverage and README wording not extracted (LICENSE file only).
- Cafe24 individual font versions/formats/dates, Maplestory format/date, Nanum version dates not found.
- 온글잎 table says "온글잎 오리지널"; collaboration fonts may carry different terms.
