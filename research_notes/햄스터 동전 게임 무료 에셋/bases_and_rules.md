# Free/open Unity bases and store/copyright rules (checked 2026-12-23)

"Opened" = the page or API was fetched. "Unverified" = search result summary only. Not legal advice.

## Q1. Which Suika-style / grid-placement Unity projects exist, and are they worth reusing?

### Takeaway
No Suika repo found is worth using as a base. The only licensed Unity Suika found is a space variant (SputnikaGame, MIT); the others checked have no licence, so study only. For furniture grids, SunnyValleyStudio (MIT, code only) is a good study reference; writing your own is the better portfolio choice.

### Cited Findings
Data below comes from the GitHub REST API and repo file trees on 2026-12-23. Code quality signals are from file lists and READMEs only; code bodies were not reviewed.

| Repo | Stars | Licence | Unity | Last push | Signals | Bundled art |
|---|---|---|---|---|---|---|
| [GeonhanLee/SputnikaGame-GameOff2023](https://github.com/GeonhanLee/SputnikaGame-GameOff2023) | 28 | MIT | 2022.3.5f1 | 2024-10-25 | 13 C# files, no tests, no asmdef | ~11 images under an MIT repo. README: "Some assets and scripts may be not included or outdated compared to the released version". No separate art licence statement |
| [jjkay03/Fruit-Basket](https://github.com/jjkay03/Fruit-Basket) | 12 | none | 6000.0.35f1 | 2025-08-24 | 11 C#, no tests | fruit PNG, SFX, Bangers font; no licence |
| [s4k10503/WatermelonGameClone](https://github.com/s4k10503/WatermelonGameClone) | 14 | none | 2022.3.22f1 | 2025-07-02 | 124 C#, 6 asmdef, 8 test files, layered architecture; needs Extenject + DOTween | sprites and audio; no licence |
| [Alexandervanderleek/Watermelon-Merge-Mobile-Game](https://github.com/Alexandervanderleek/Watermelon-Merge-Mobile-Game) | 9 | none | 2022.3.13f1 | 2024-05-13 | 33 C# (some are SDK files), AdMob banner/interstitial, shop, save | includes third-party folders ("Arlan Trindade/Free emojis pixel art", "2D Casual UI"); their terms do not transfer to you |
| [ShathaCode/MergeIt_Game](https://github.com/ShathaCode/MergeIt_Game) | 1 | none | 6000.5.10f1 | 2026-12-02 | 25 C#, 1 asmdef, ScriptableObject themes; README says course project | sprites and audio; no licence, art source not stated in the Credits section |
| [andrewji-zhou/Suika-Game](https://github.com/andrewji-zhou/Suika-Game) | 0 | none | 2021.3.24f1 | 2026-10-16 | 5 C#, prototype | fruit PNG; no licence |
| [yusufuca/MergeFruits](https://github.com/yusufuca/MergeFruits) | 0 | none | 2022.3.62f1 | 2026-09-27 | 4 C#, ScriptableObject tiers, explosion impulse on merge | sprites, audio; no licence |
| [YusufPala1/Fruits-Are-Getting-Bigger](https://github.com/YusufPala1/Fruits-Are-Getting-Bigger) | 0 | none | 6000.5.3f1 | 2026-12-13 | 11 C#, ScriptableObject data | no licence |
| [SunnyValleyStudio/Grid-Placement-System-Unity-2022](https://github.com/SunnyValleyStudio/Grid-Placement-System-Unity-2022) | 174 | MIT | 2022 (title) | 2023-05-25 | 10 C#: GridData, PlacementSystem, PreviewSystem, place/remove states; tutorial series | none (13 files, code only). 3D, README says it works for 2D |
| [Solfylte/Grid-Placement-system](https://github.com/Solfylte/Grid-Placement-system) | 38 | CC0-1.0 (GitHub detection) | 2019.3.15f1 | 2021-10-03 | 13 C#, demo | textures, sprites, one click sound inside the CC0 repo; origin not stated |
| [emirakssoy/unity-procedural-furniture](https://github.com/emirakssoy/unity-procedural-furniture) | 1 | MIT | not found | 2026-01-30 | 5 C#, 2 asmdef; procedural auto-placement, not player decorating | none |
| [manlaig/object_placement_unity](https://github.com/manlaig/object_placement_unity) | ~58 (unverified) | MIT (page text) | unverified | unverified (2018 project per search) | RTS placement | unverified |
| [RF103T/faesim-room-unity](https://github.com/RF103T/faesim-room-unity) | 0 | no MIT text on page; none per search API | unverified | unverified | room decoration system | unverified |

- Without a licence, default copyright applies: "no one may reproduce, distribute, or create derivative works from your work" — [GitHub Docs](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository)
- MIT allows use, modification and sale; the copyright and permission notice must be included in all copies or substantial portions — [OSI MIT](https://opensource.org/license/mit)
- Asset Store: [Watermelon Game Complete Project](https://assetstore.unity.com/packages/templates/packs/watermelon-game-complete-project-298442) by UshiSoft, $9 (paid), v1.3.0 released 2026-05-18, original Unity 6000.4.6f1, Built-in pipeline shown compatible and URP/HDRP "Not compatible", needs free DOTween, not enough ratings.
- Asset Store: [Grid Placement System](https://assetstore.unity.com/packages/tools/game-toolkits/grid-placement-system-218314), $19.99 (paid), v2.2.0 released 2023-02-07, Unity 2020.3.32, licence type "Extension Asset" (per seat).
- Asset Store EULA (page says last updated 2024-12-04): assets may be shipped embedded in a product with "substantial, original content not obtained through the Unity Asset Store", must not be a substantial portion of it; monetizing and modifying are allowed — [EULA 2.2.1](https://unity.com/legal/as-terms)
- Same EULA forbids using the Asset Store or Assets to train AI "without the express consent from the Provider and/or Unity", explicitly including using Assets "for data sets, in the creation process, or as inputs for artificial intelligence or machine learning model programs" — [EULA](https://unity.com/legal/as-terms)

### Inferences
- **Important for the "give AI reference/training images first" art workflow:** do not feed Unity Asset Store art (free ones included) to an image generator as reference or training input. Check each itch.io / other pack licence for the same kind of ban.
- Asset Store assets likely cannot sit in a public portfolio GitHub repo, because the licence covers distribution only as embedded in the product. Keep them out via .gitignore.
- Suika core (Rigidbody2D + CircleCollider2D, tier ScriptableObject, same-tier collision with a once-only merge guard, game-over line, next preview) is small. Writing it yourself is cheaper than adapting a template and better for a portfolio.
- Study picks: s4k10503 (architecture and tests), yusufuca (merge impulse), Alexandervanderleek (mobile ads and shop flow), SunnyValleyStudio (grid placement states).
- A repo licence does not prove the uploader owned the bundled art. Use none of the bundled art.

### Gaps
- GitHub anonymous API limit stopped full metadata for manlaig, RF103T, barryclown.
- Fab, itch.io and OpenUPM were not searched systematically. Other paid templates seen in search only (Candy Merge etc.) are unverified.
- No search run for a free Asset Store Suika template; absence is not proven.

## Q2. What do Google Play and Apple require for pre-made AI art, IP, copycats, disclosure?

### Takeaway
On the opened pages, neither store requires disclosure for pre-made AI art that the app does not generate at runtime. The real risks are IP ownership, impersonation and the copycat/spam rules, which hit a Suika-style game directly.

### Cited Findings
Google Play
- AI policy defines AI-generated content as "content that is created by generative AI models based on user prompts", and its duties apply to "apps that generate content using AI" (including in-app reporting) — [AI-Generated Content policy](https://support.google.com/googleplay/android-developer/answer/13985936?hl=en)
- Not covered: "Apps that merely host AI-generated content and are unable to create content using AI" — [Understanding the AI-Generated Content policy](https://support.google.com/googleplay/android-developer/answer/14094294?hl=en)
- "We don't allow apps or developer accounts that infringe on the intellectual property rights of others (including trademark, copyright, patent, trade secret, and other proprietary rights)", nor apps that encourage or induce infringement — [IP policy](https://support.google.com/googleplay/android-developer/answer/9888072?hl=en)
- Impersonation examples include icons/titles falsely implying a relationship (e.g. a national emblem implying government affiliation) and "App titles and icons that are so similar to those of existing products or services that users may be misled" — [Impersonation](https://support.google.com/googleplay/android-developer/answer/9888374?hl=en)
- "We don't allow apps that merely provide the same experience as other apps already on Google Play. Apps should provide value to users through the creation of unique content or services." Example: "Copying content from other apps without adding any original content or value." — [Spam / Repetitive Content](https://support.google.com/googleplay/android-developer/answer/9899034?hl=en)

Apple (guidelines page "Last Updated: October 16, 2026") — [App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/)
- 4.1(a): "Come up with your own ideas... Don't simply copy the latest popular app on the App Store, or make some minor changes to another app's name or UI and pass it off as your own."
- 4.1(c): no other developer's icon, brand or product name in your icon or name without approval.
- 4.3(b): "Don't submit apps that are indistinguishable from what's already widely available. Opportunistically creating variants of existing app categories or popular apps degrades App Store discovery..."
- 5.2: "Make sure your app only includes content that you created or that you have a license to use."
- 5.2.1: no protected third-party material without permission, no copycat representations, names or metadata; submit as the owner or licensee of the rights.
- 2.3.9: you are responsible for rights to all materials in icons, screenshots and previews.
- A search of the indexed guidelines for "artificial intelligence / AI-generated" returned no section about AI art in apps.

Suika name (unverified, search summary only)
- Aladdin X has publicly disowned clones such as "The Suika Game" on PS Store — [Automaton](https://automaton-media.com/en/news/20231101-22756/), [Game*Spark](https://www.gamespark.jp/article/2024/01/09/137343.html)
- A USPTO "SUIKA GAME" Class 9 application by Aladdin X filed April 2026 is listed as pending on an aggregator — [markinton](https://markinton.com/trademark/suika-game-99783277)

### Inferences
- Keep "Suika", "수박게임", watermelon art and the original's UI look out of title, icon and keywords.
- Coins + animals theme plus hamster-home decorating is a meaningful differentiation against 4.1/4.3(b) and Play repetitive content. Make it visible in the first screenshots.
- Keep an asset ledger (file, source URL, licence, date, AI tool and its terms) as proof if a store asks.

### Gaps
- Play Console forms, metadata policy and Families policy were not opened. If the listing targets children (cute animals), Families and ad-SDK rules need a separate check.
- No official statement saying "pre-made AI art needs no disclosure"; this is inferred from policy scope.
- AI image tool terms (who owns output, commercial use) were not checked.

## Q3. What do the licences mean for a game with ads, and which to avoid?

### Takeaway
Safe: CC0, MIT (keep notice), OFL fonts (keep licence text), OGA-BY. Avoid: any NC, GPL art, and on iOS also CC BY-SA and ideally CC BY unless the author gives permission, because their ban on technical restrictions conflicts with App Store DRM.

### Cited Findings
- CC0: copy, modify, distribute "even for commercial purposes, all without asking permission"; does not affect patent, trademark, publicity or privacy rights — [CC0 deed](https://creativecommons.org/publicdomain/zero/1.0/)
- CC BY 4.0: sharing requires creator identification, copyright notice, licence notice, disclaimer notice, link, and indication of changes; you may not apply "Effective Technological Measures" that restrict recipients' licensed rights — [legal code](https://creativecommons.org/licenses/by/4.0/legalcode.txt)
- CC BY-SA 4.0: commercial use allowed; attribution; remixes must be distributed under the same licence; no legal or technological restrictions — [deed](https://creativecommons.org/licenses/by-sa/4.0/)
- CC NonCommercial = "not primarily intended for or directed towards commercial advantage or monetary compensation" — [BY-NC legal code](https://creativecommons.org/licenses/by-nc/4.0/legalcode.txt)
- CC FAQ: DRM / effective technological measures may not be applied to CC-licensed material — [CC FAQ](https://creativecommons.org/faq/)
- OpenGameArt FAQ: "Apple's App Store in particular has been found to have usage terms that conflict with the terms of the GNU GPL, the GNU LGPL, CC-BY-SA, and CC-BY"; many artists will give permission if asked; all authors of derivative or multi-author work must agree — [OGA FAQ](https://opengameart.org/content/faq)
- OGA-BY 3.0/4.0 are CC BY derivatives that remove the restriction on technical measures, made for DRM platforms; credit still required — [OGA FAQ](https://opengameart.org/content/faq)
- FSF: the App Store's usage rules restrict software in a way that conflicts with the GPL — [FSF](https://www.fsf.org/blogs/licensing/more-about-the-app-store-gpl-enforcement)
- OFL: design output (logos, graphics) is free of conditions; bundling the font in a mobile app requires at minimum the copyright statement, licence notice and licence text — [OFL FAQ 1.1, 1.20](https://openfontlicense.org/ofl-faq/)
- OGA suggested credit format: "[asset name]" by [author name] licensed [license(s)]: [asset url] — [OGA FAQ](https://opengameart.org/content/faq)

### Inferences
- A game with ads is commercial, so NC material is out.
- Avoid BY-SA also on Android: share-alike attaches to modified art (e.g. a recoloured or animal-faced sprite would have to be released under BY-SA).
- Practical order of preference: CC0, then permissive publisher licences (check each), then OGA-BY / CC BY with an in-game credits screen.
- OGA assets often carry several licences; pick one and record which.

### Gaps
- Apple's own EULA text was not opened; the CC BY / App Store conflict rests on OGA and FSF pages. Whether CC BY is truly breached by App Store distribution is debated; treat as a risk, not settled law.
- Individual asset-site licences (Kenney, itch.io packs) are outside these notes.

## Q4. Bank of Korea rules on coin images

### Takeaway
BOK holds copyright in coin and banknote designs and allows use, including commercial products, within its usage standard (current version effective 2025-04-01). Original coins with only an amount and an animal, not copying BOK design elements, are low risk; do not turn the real 100-won portrait into an animal.

### Cited Findings
All from [화폐도안 이용기준](https://www.bok.or.kr/portal/main/contents.do?menuNo=200392) unless noted.
- BOK holds the copyright on its banknote and coin designs; current standard 개정시행 2025-04-01.
- Definitions: 화폐도안 = 도안 소재, 글자, 색상, 규격 등을 포함하는 종합적인 디자인. 이용 = using all or part to make any tangible or intangible image "화폐와 유사한 인상을 줄 수 있는".
- General principles (3조): free to use per the standard, but not (가) in ways that encourage forgery or could be mistaken for real money; (나) separating only the portrait, or altering the portrait figure; (다) obscene, violent, gambling-like (사행성), offensive or otherwise dignity-damaging use.
- 4조④: the print-size and SPECIMEN rules for banknotes (①–③) do not apply to coin designs.
- 5조 나: coin imitations (printed or reproduced objects with similar material and look) must be ≥150% or ≤75% of real size and must not use metal. Other methods need prior approval (6조); approvals last 6 months (8조②).
- 9–10조: BOK may warn and demand correction, then pursue civil/criminal liability; the user bears all responsibility.
- Since September 2024 commercial use is allowed in a limited way: anyone may make and sell products using currency designs within the standard — [FAQ](https://www.bok.or.kr/portal/main/contents.do?menuNo=201753)
- FAQ: parts other than the person may be modified; altering a figure's pose/expression or drawing a banknote figure as an illustration is not allowed (portrait artists' moral rights) — [FAQ](https://www.bok.or.kr/portal/main/contents.do?menuNo=201753)
- Penalty stated on BOK's coin page: violation of the standard can be punished under copyright law by up to 5 years' imprisonment or a fine up to 50 million won — [BOK 현용주화](https://www.bok.or.kr/portal/main/contents.do?menuNo=200367)
- Coin motifs include 500원 crane, 5원 turtle ship, plus amount, year and issuer name — [BOK 현용주화](https://www.bok.or.kr/portal/main/contents.do?menuNo=200367). The 100원 portrait (Yi Sun-sin), 50원 rice ear and 10원 Dabotap are from a search summary only (unverified on an opened page).

### Inferences
- A digital game sprite is not a physical "모조품", so the size/metal rule likely does not apply; 3조 still does.
- Safe design: own drawing, no 한국은행 lettering, no year, no crane/portrait/Dabotap/rice motifs, clearly cartoon face, amount only.
- Avoid gambling-style presentation (slot machines, loot boxes themed on the coins).
- If in doubt, ask BOK 발권정책팀 (phone on the page: 02-759-4084).

### Gaps
- No BOK guidance specific to games or apps was found.
- Whether an amount + original animal coin counts as "화폐도안" at all is not answered officially.

## Q5. Korea: copyright protection of AI-generated images

### Takeaway
Purely AI-generated output is not protected; only parts with human creative contribution can be registered. A rule requiring disclosure of AI use at registration is being planned, not yet in force as of the 2026-11-12 report.

### Cited Findings
- The MCST / Korea Copyright Commission "생성형 인공지능 활용 저작물의 저작권 등록 안내서" was published June 2025 (50 pages) — [저작권위원회 게시물](https://www.copyright.or.kr/information-materials/publication/research-report/view.do?brdctsno=54253) (post opened; the PDF itself was not)
- Parts where human creative contribution is recognised in work made with GAI as a tool can be registered; registration effect covers only those parts (e.g. human text + AI art in a comic: only the text). The guide looks at "통제가능성" and "예측가능성" for added human work. A GAI developer is not the author — [법률신문 summary of the guide](https://www.lawtimes.co.kr/news/articleView.html?idxno=209882) (law-firm style commentary, secondary)
- 2026-11-12 MCST official: there is currently no duty to mark AI use at registration; MCST is pushing amendments to require stating whether and where AI was used; output generated without human creative intervention is in principle not protected; a revised guide is targeted for end-2026 or early 2027 — [ZDNet Korea](https://zdnet.co.kr/view/?no=20261112160345)

### Inferences
- Raw AI art in the game may be copyable by others without copyright remedy. Redraw/edit key art (hamster, coins) by hand and keep prompts, layers and version history.
- Code you write yourself is ordinary protected work and the stronger portfolio evidence.
- Lack of copyright in raw output does not stop you shipping it; infringement risk (output resembling existing characters) remains.

### Gaps
- Guide PDF not read directly; details come from secondary summaries.
- Check for the revised guide in early 2027.
- No Korean rule found on AI labelling duties for game art (e.g. AI Basic Act transparency duties were not researched).
