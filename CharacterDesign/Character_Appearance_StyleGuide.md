# Chaos Dice Character Appearance Style Guide

이 문서는 새 플레이어 캐릭터를 추가하거나 이미지 생성을 다시 할 때 반드시 먼저 읽는 공통 외형 기준이다. 목표는 모든 캐릭터가 서로 다른 직업과 성격을 가지면서도 같은 게임의 같은 종족처럼 보이게 하는 것이다.

## Core Rule

모든 플레이어 캐릭터는 **사람처럼 생활하는 고렘**이다.

직업, 무기, 의상, 포즈는 캐릭터마다 달라도 몸의 첫인상은 항상 고렘이어야 한다. 새 캐릭터를 그릴 때는 “사람 캐릭터에 돌 느낌을 더한 것”이 아니라, “고렘 몸 위에 직업 의상과 소품을 얹은 것”으로 접근한다.

## Current Sprite Style Override

현재 최종 목표 그림체는 **오래된 동화책 삽화처럼 보이는 손그림 2D 게임 스프라이트**다. 새 캐릭터를 생성할 때는 아래 기준을 기존 스타일 규칙보다 우선한다.

기준 이미지:

- 외형 디자인 기준: `GeneratedGameSprites/Transparent/Standing/HandPaintedStorybookNoShadowDark`
- 색채와 명암 기준: `GeneratedConceptArt_Refined`

두 기준은 역할이 다르다. 새 캐릭터를 만들 때는 `HandPaintedStorybookNoShadowDark`의 캐릭터 외형 디자인을 우선 유지하고, `GeneratedConceptArt_Refined`의 색채와 명암 감각을 적용한다.

외형 디자인 기준에서 참고할 것:

- 캐릭터별 큰 실루엣.
- 몸통 형태, 잎 장식, 팔 개수, 발 형태.
- 보석의 크기, 개수, 위치.
- 의상 구조와 소품 배치.
- 직업이 읽히는 대표 소품의 종류와 비중.

색채와 명암 기준에서 참고할 것:

- 몸통, 청록 부위, 의상, 소품의 상대적인 색상 관계.
- 회색이 섞인 탁하고 어두운 흙갈색 몸통, 탁한 청록 보석/팔다리, 바랜 크림색 의상, 적갈색 포인트의 조합.
- 밝은 주황 갈색이 아니라 차분하고 무거운 흙갈색 중심의 모바일 게임용 색감.
- 부위별 기본색 관계. 넓은 그림자 면보다 평평한 단색 면을 우선한다.
- 과한 질감보다 선명한 색면과 낮은 단계의 명암을 우선하는 방식.

충돌 시 우선순위:

1. 캐릭터의 외형 디자인, 실루엣, 소품 구성은 `HandPaintedStorybookNoShadowDark`를 따른다.
2. 색상 관계는 `GeneratedConceptArt_Refined`를 참고하되, 몸통색과 명암 처리는 이 문서의 어두운 흙갈색/평면 단색 규칙을 우선한다.
3. 배경, 바닥 그림자, 콘셉트 아트용 구도는 따라 하지 않는다. 최종 스프라이트는 문서의 크로마키/투명 배경 규칙을 따른다.

핵심 방향:

- 현대적인 벡터 일러스트나 깔끔한 셀 애니메이션 채색처럼 보이면 안 된다.
- 작고 귀여운 2D 게임 스프라이트지만, 외형 디자인은 `HandPaintedStorybookNoShadowDark`처럼 직업별 실루엣과 소품이 분명해야 한다.
- 색채와 명암은 `GeneratedConceptArt_Refined`의 저채도 관계를 참고하되, 몸통은 더 어둡고 탁한 회갈색 흙덩어리로 잡는다.
- 전체 색상은 낮은 채도의 어두운 회갈색, 탁한 청록색, 바랜 크림색, 적갈색, 황토색, 세피아색으로 제한한다.
- 순수한 검정, 순수한 흰색, 밝고 선명한 원색은 사용하지 않는다.
- 전체 이미지에 따뜻한 베이지/세피아 톤이 약하게 깔려 있어야 한다.

선화:

- 외곽선은 순수 검정이 아니라 짙은 먹갈색이다.
- 선은 이전 플랫 버전보다 더 굵고 약간 불규칙한 손그림 선이다.
- 최종 스프라이트 크기에서도 외곽선의 굵기 변화와 손그림 흔들림이 보여야 한다.
- 외곽선은 현재 깨끗한 디지털 셀 채색 결과보다 약 2.5~3배 굵게 잡는다.
- 캐릭터 외곽에 보라색 또는 자홍색 테두리가 남으면 안 된다. 투명 영역과 맞닿는 가장 바깥 픽셀은 반드시 짙은 먹갈색 외곽선이어야 한다.
- 선 굵기는 일정하지 않고, 손으로 눌러 그린 것처럼 압력 변화와 미세한 흔들림이 있어야 한다.
- 선 가장자리는 완벽하게 매끄러운 벡터 곡선이 아니라 약간 불규칙해야 한다.
- 내부선은 외곽선보다 얇게 유지한다.
- 내부선을 새로 많이 추가하지 않는다. 박음질과 장식선은 디자인을 알아볼 수 있는 최소한의 단선으로만 표현한다.
- 단, 캐릭터를 읽기 어려울 정도로 지저분하거나 깨져 보이면 안 된다.

채색과 질감:

- 최우선 인상은 거친 회화가 아니라 단순하고 평면적인 손그림 2D 게임 스프라이트다.
- 낡은 인쇄물 느낌은 보조 요소이며, 캐릭터를 처음 보았을 때는 선과 큰 단색 면이 먼저 보여야 한다.
- 매끄러운 디지털 셀 채색처럼 보이면 안 된다.
- 몸통, 팔, 발, 옷, 소품 면적의 95% 이상을 하나의 평평한 무광 단색으로 채운다.
- 팔, 발, 잎, 보석, 집게, 리본에는 명암을 넣지 않는다.
- 표면을 덮는 질감 필터를 전부 제거한다.
- 표면 질감을 완전히 깨끗하게 만들지는 않는다.
- 큰 몸통에만 경계가 흐린 저대비 색 얼룩을 2~3개 넣는다.
- 몸통 얼룩은 빛과 입체를 설명하는 그림자가 아니다.
- 몸통 얼룩은 오른쪽이나 아래쪽에 몰린 조명 그림자처럼 배치하지 않는다.
- 몸통 얼룩은 낡은 인쇄물의 색 농도가 조금 달라진 것처럼 방향성 없이 불규칙하게 배치한다.
- 팔, 발, 옷, 소품, 보석에는 얼룩을 넣지 않고 평평한 단색을 유지한다.
- 작은 소품, 테두리, 얼굴 보석, 손, 발은 거의 단색에 가깝게 유지한다.
- 참고 이미지의 저해상도 입자와 압축 흔적을 고해상도 표면무늬로 확대해서 재현하지 않는다.
- 얼룩 하나하나에 독립적인 외곽선이나 셀 모양의 경계가 생기면 안 된다.
- 모든 부위에 동일한 질감 필터를 덮지 않는다. 표면 전체에 걸친 질감 레이어, 노이즈 레이어, 종이결 레이어는 사용하지 않는다.

금지되는 질감:

- 몸통을 덮는 촘촘한 돌무늬
- 작은 돌, 자갈, 조약돌 무늬
- 작은 원형 얼룩이 반복되는 세포 무늬
- 모자이크, 비늘 같은 표면
- 스펀지로 찍은 듯한 반복 패턴
- 촘촘한 점묘와 반복 노이즈
- 종이결, 천결, 돌결을 흉내 낸 표면 필터
- 작은 점을 많이 뿌린 표면
- 균열 무늬
- 몸통 전체를 덮는 암석 질감
- 전체를 덮는 종이 질감, 노이즈, 자갈무늬, 세포무늬, 모자이크 질감

색상 기준:

- 색상 관계의 참고 기준은 `GeneratedConceptArt_Refined` 폴더의 이미지들이다. 단, 몸통색과 명암 처리는 이 문서의 어두운 흙갈색/평면 단색 규칙을 우선한다.
- 몸통색은 밝은 주황 갈색이 아니라 회색이 섞인 탁하고 어두운 흙갈색을 사용한다.
- 청록색 부위는 회색이 섞인 먼지 낀 블루그린을 사용한다. 너무 선명하거나 네온처럼 보이면 안 된다.
- 앞치마와 흰 계열 의상은 순백색이 아니라 바랜 크림색이다.
- 앞치마는 누렇게 바랜 크림색으로 만들고 중앙의 밝은 그라데이션을 제거한다.
- 적색 계열 의상, 벨트, 끈은 선명한 빨강이 아니라 어두운 벽돌색이다.
- 노란 잎은 선명한 노랑이 아니라 황토색/머스터드색 계열이다.
- 색상은 전체적으로 현재 결과보다 약간 더 바랜 방향으로 조정한다.
- 전체 팔레트는 부위 구분이 명확해야 하지만, 몸통은 차분하고 무거운 흙갈색으로 유지한다.

명암:

- 명암은 거의 쓰지 않고, 각 부위의 평평한 무광 단색을 우선한다.
- 강한 광원, 광택, 반사광, 테두리광, 흰색 하이라이트는 사용하지 않는다.
- 보석과 청록 팔다리에 반짝이는 하이라이트나 투명한 보석 렌더링을 넣지 않는다.
- 부드러운 그라데이션, 넓은 셀 셰이딩, 가장자리 하이라이트, 반사광을 모두 제거한다.
- 팔, 발, 몸통, 앞치마에 들어간 에어브러시 음영과 입체적인 볼륨 셰이딩을 모두 제거한다.
- 집게의 흰색 하이라이트와 금속 광택을 제거하고, 바랜 회갈색의 단순한 평면 도형으로 채색한다.
- 잎과 코의 밝은 하이라이트를 제거한다.
- 청록색 팔과 발의 밝은 반사광과 부드러운 음영을 제거한다.
- 필요하면 작은 저대비 그림자색만 제한적으로 사용한다.
- 그림자는 형태를 읽게 하는 작은 저대비 면으로만 사용하며, 부드러운 그라데이션이나 넓은 셀 셰이딩 면으로 만들지 않는다.
- 질감이나 얼룩보다 부위별 색상 구분과 명확한 실루엣을 우선한다.

고렘 신체:

- 고렘 몸통은 사실적인 암석 표면이 아니다. 회갈색의 단순한 둥근 덩어리에 은은한 색 농담이 얹힌 형태다.
- 몸통, 팔, 발, 옷, 소품, 보석에는 투명하거나 반투명한 부분이 있어서는 안 된다.
- 배경 제거 후 캐릭터 내부의 모든 색 영역은 알파 255인 불투명 픽셀이어야 한다.
- 팔의 개수는 항상 짝수개로 만든다.
- 보석은 작게 줄이지 말고, 위치와 개수를 캐릭터마다 다르게 둔다.

소품:

- 앞치마, 집게, 마이크, 큐대, 영수증 프린터 같은 소품은 직업이 읽힐 정도로 단순하게 그린다.
- 소품도 같은 짙은 갈색 손그림 선과 낮은 대비의 단색 면으로 그린다.
- 실제 천, 금속, 플라스틱처럼 사실적으로 묘사하지 않는다.

현재 기준 레퍼런스 폴더:

- 외형 디자인 기준: `GeneratedGameSprites/Transparent/Standing/HandPaintedStorybookNoShadowDark`
- 색채/명암 기준: `GeneratedConceptArt_Refined`

## Reference Files

기본 고렘 형태:

- `Golem1.png`
- `Golem2.png`
- `Golem3.png`
- `Golem4.png`

외형 디자인 기준 스프라이트:

- `GeneratedGameSprites/Transparent/Standing/HandPaintedStorybookNoShadowDark/Character_ChickenBoss_GolemHandPainted_Standing_NoShadow_Dark.png`
- `GeneratedGameSprites/Transparent/Standing/HandPaintedStorybookNoShadowDark/Character_TrotSinger_GolemHandPainted_Standing_NoShadow_Dark.png`
- `GeneratedGameSprites/Transparent/Standing/HandPaintedStorybookNoShadowDark/Character_PoolPlayer_GolemHandPainted_Standing_NoShadow_Dark.png`
- `GeneratedGameSprites/Transparent/Standing/HandPaintedStorybookNoShadowDark/Character_StoreClerk_GolemHandPainted_Standing_NoShadow_Dark.png`
- `GeneratedGameSprites/Transparent/Standing/HandPaintedStorybookNoShadowDark/Character_TableTennis_GolemHandPainted_Standing_NoShadow_Dark.png`
- `GeneratedGameSprites/Transparent/Standing/HandPaintedStorybookNoShadowDark/Character_TaekwondoMaster_GolemHandPainted_Standing_NoShadow_Dark.png`

색채/명암 기준 콘셉트:

- `GeneratedConceptArt_Refined/Character_ChickenBoss_ConceptArt_Refined.png`
- `GeneratedConceptArt_Refined/Character_TrotSinger_ConceptArt_Refined.png`
- `GeneratedConceptArt_Refined/Character_PoolPlayer_ConceptArt_Refined.png`
- `GeneratedConceptArt_Refined/Character_StoreClerk_ConceptArt_Refined.png`
- `GeneratedConceptArt_Refined/Character_TableTennis_ConceptArt_Refined.png`
- `GeneratedConceptArt_Refined/Character_TaekwondoMaster_ConceptArt_Refined.png`

게임용 투명 스프라이트:

- `GeneratedGameSprites/Transparent/*_Portrait.png`
- `GeneratedGameSprites/Transparent/*_Standing_TopView.png`
- `GeneratedGameSprites/Transparent/*_UIStanding.png`
- `GeneratedGameSprites/Transparent/*_UIStanding_Shadow.png`

## Shared Visual Identity

스타일은 단순한 2D 인디 카툰 게임 아트다.

- 두껍고 약간 불규칙한 짙은 먹갈색 손그림 외곽선.
- 큰 색면 위주의 낮은 디테일.
- 평평한 무광 단색 위주의 채색.
- 둥글고 짧은 치비 비율.
- 귀엽고 친근한 인상.
- 괴물, 리얼한 석상, 고해상도 판타지 일러스트처럼 보이면 안 된다.
- 광택이 강한 애니메이션풍, 사실적 렌더링, 회화적 콘셉트 아트는 피한다.

## Golem Anatomy

고렘은 매번 완전히 같은 몸이 아니다. 같은 종족으로 보이되 개체 차이가 있어야 한다.

공통 요소:

- 흙색 또는 점토색 몸통.
- 얼굴에 박힌 청록색 또는 블루그린 계열의 보석.
- 청록색 짧은 팔과 다리.
- 두꺼운 어두운 외곽선.
- 인간형 눈, 입, 눈썹은 만들지 않는다.
- 얼굴에는 보석과, 외형상 필요한 경우의 짧은 돌기 또는 작은 코만 둔다.
- 코가 있더라도 인간 코처럼 콧구멍, 콧등, 콧방울을 묘사하지 않는다.
- 보석, 장식, 소품, 로고가 별도의 눈, 입, 표정, 얼굴처럼 보이면 안 된다.
- 몸통 표면은 거의 평평한 무광 단색이며, 넓고 흐릿한 저대비 색 얼룩만 최대 2~3개 허용한다.
- 몸통에는 촘촘한 돌무늬, 자갈무늬, 세포무늬, 모자이크, 종이결, 점묘, 반복 노이즈, 작은 점, 균열을 넣지 않는다.

몸통 변주:

- 단일 둥근 몸통.
- 납작한 타원형 몸통.
- 세로로 긴 달걀형 몸통.
- 머리와 몸통이 나뉜 2단 구조.
- 넓고 묵직한 몸통.
- 날씬하고 긴 몸통.

머리 장식 변주:

- 아무 장식 없음.
- 노란 잎 1개.
- 노란 잎 2개.
- 짧은 돌기 또는 작은 코. 단, 인간의 코처럼 세부 묘사하지 않는다.

발 변주:

- 작은 발 2개.
- 짧은 발 4개.
- 여러 개의 짧은 발이 줄지어 있는 형태.

중요한 제한:

- 모든 캐릭터에 잎을 붙이지 않는다.
- 모든 캐릭터를 같은 둥근 몸으로 만들지 않는다.
- 직업 의상이 고렘 몸통을 덮어 고렘 실루엣을 지우면 안 된다.

## Proportions

기본 비율은 작고 둥근 치비 실루엣이다.

- 머리와 몸통을 합친 전체 실루엣이 단순해야 한다.
- 팔은 짧고 굵은 말랑한 덩어리처럼 보인다.
- 손가락은 거의 그리지 않는다. 필요하면 벙어리장갑 같은 단순 형태로 처리한다.
- 다리는 짧고 안정적이어야 한다.
- 몸 전체는 작은 HUD 아이콘에서도 알아볼 수 있어야 한다.
- 세부 장식보다 큰 실루엣과 대표 소품을 우선한다.

## Color Rules

공통 팔레트:

- 몸통: 회색이 섞인 탁하고 어두운 흙갈색 계열.
- 얼굴 보석/팔다리: 청록, 민트, 블루그린 계열.
- 외곽선: 검정에 가까운 짙은 먹갈색.

캐릭터별 색:

- 직업 의상은 캐릭터성을 위해 자유롭게 정한다.
- 단, 채도는 너무 높지 않게 하고, 기존 캐릭터처럼 muted tone을 사용한다.
- 의상 색은 2~3개 정도의 큰 덩어리로 제한한다.
- 작은 포인트 색은 1개만 추가한다.

금지:

- 네온색을 캐릭터 본체에 많이 쓰지 않는다.
- `#00ff00`은 크로마키 배경 전용이므로 캐릭터 내부 색으로 쓰지 않는다.
- 금속, 보석, 유리 효과를 과하게 반짝이게 만들지 않는다.

## Clothing And Props

직업은 의상과 소품으로 읽혀야 한다.

좋은 방식:

- 캐릭터 직업을 즉시 설명하는 대표 소품 1개를 크게 넣는다.
- 보조 소품은 0~1개만 작게 넣는다.
- 의상은 고렘 몸 위에 걸친 간단한 레이어로 표현한다.
- 직업 정보는 실루엣을 보조해야지, 몸 전체를 복잡하게 덮으면 안 된다.

예시:

- 치킨집 사장: 앞치마, 집게, 닭다리 장식.
- 트로트 가수: 무대 재킷, 마이크, 작은 반짝이.
- 당구 선수: 조끼, 큐대, 초크.
- 탁구 캐릭터: 라켓, 스포츠복.
- 태권도 캐릭터: 도복, 띠, 발차기 포즈.

Chaos Dice 연결 장치:

- 가능하면 작은 주사위 점, 주사위 핀, 주사위 참 장식을 1개 넣는다.
- 이 장식은 작아야 하며 캐릭터의 주 소품보다 눈에 띄면 안 된다.

## Posing

포즈는 캐릭터의 전투 역할과 직업을 동시에 설명해야 한다.

- 탱커/근접형: 낮고 안정적인 자세, 몸통이 넓어 보이게.
- 원거리형: 손이나 도구가 위쪽 또는 전방을 향하게.
- 스킬 캐스터형: 마이크, 부적, 도구 등으로 에너지를 내보내는 느낌.
- 민첩형: 한쪽 발이나 팔이 살짝 움직이는 동세.

포즈 제한:

- 액션이 커도 전체 실루엣은 단순해야 한다.
- 팔과 소품이 화면 밖으로 나가면 안 된다.
- 인간 얼굴 표정을 만들지 않는다. 고렘 얼굴은 보석과 필요한 경우의 짧은 코만으로 단순하게 유지한다.

## Asset Types

새 캐릭터는 최소한 아래 산출물을 같은 규칙으로 만든다.

### Portrait

용도:

- HUD 초상화 버튼.
- 캐릭터 정보창.
- `CharacterData.portrait`.

구도:

- 정사각형 캔버스.
- 전면 3/4 뷰.
- 얼굴과 상체가 크게 보이게.
- 투명 여백을 충분히 둔다.
- 작은 HUD 크기에서도 얼굴 보석, 몸통, 대표 소품이 읽혀야 한다.

### Standing_TopView

용도:

- 인게임 전투 화면의 플레이어 캐릭터.

구도:

- 전신.
- 위에서 내려다보는 3/4 후면 시점.
- 캐릭터는 화면 아래에 배치되어 위쪽의 몬스터를 바라본다는 전제로 그린다.
- 등, 머리 뒤쪽, 의상 뒤쪽이 보여야 한다.
- 대표 소품은 위쪽 또는 전방을 향하게 한다.
- 발이 보여야 하고, 바닥이나 그림자는 넣지 않는다.

### UIStanding

용도:

- UI에서 더 크게 보여주는 전신 캐릭터.

구도:

- 전면 또는 전면 3/4 뷰.
- 캐릭터성과 직업 소품이 명확해야 한다.
- Portrait보다 몸 전체 비율을 더 잘 보여준다.

### UIStanding_Shadow

용도:

- UI용 전신 캐릭터에 그림자가 필요한 경우.

구도:

- `UIStanding`과 같은 캐릭터 형태.
- 그림자는 캐릭터 밑에만 부드럽고 작게 둔다.
- 그림자가 캐릭터 실루엣을 흐리게 만들면 안 된다.

## Image Generation Background

소스 이미지 생성 시 기본 배경은 평평한 `#00ff00` 크로마키다.

배경 규칙:

- 완전한 단색 `#00ff00`.
- 그림자 없음.
- 그라데이션 없음.
- 바닥 없음.
- 장면 배경 없음.
- UI 프레임 없음.
- 텍스트와 워터마크 없음.

투명 PNG로 변환한 최종 파일에는 배경이 없어야 한다.
단, 투명해야 하는 부분은 배경뿐이다. 캐릭터의 몸통, 팔, 발, 옷, 소품, 보석 내부에는 투명하거나 반투명한 픽셀이 있어서는 안 된다.

## Prompt Pattern

새 캐릭터 프롬프트는 아래 구조를 유지한다. 캐릭터별로 바꾸는 부분은 `[]` 안에 둔다.

```text
Use case: stylized-concept
Asset type: Unity 2D [HUD character portrait / in-game top-view standing character sprite / UI standing character sprite]
Design reference: Use `GeneratedGameSprites/Transparent/Standing/HandPaintedStorybookNoShadowDark` as the primary visual-design reference. Preserve the character silhouette language, body archetypes, gem size/count/placement logic, limb count, head decorations, outfit structure, and job-prop placement from that folder. Do not copy its heavy texture or overly dark color treatment if it conflicts with the color reference.
Color and shading reference: Use `GeneratedConceptArt_Refined` only for relative color separation. Change the body color to a muted dark earth-brown mixed with gray, not bright orange-brown. Keep dusty teal limbs/gems, faded cream clothing, muted red-brown accents, mustard ochre leaves, and clear part separation. Do not copy its gradients, floor shadow, broad cel shading, highlights, scene background, or concept-art framing.
Reference style: Match the current Chaos Dice reference style: old storybook-like hand-drawn 2D game sprite, very thick irregular dark ink-brown hand-drawn line art with natural wobble, character designs based on `HandPaintedStorybookNoShadowDark`, cute friendly clay golem, not modern vector art, not smooth vector curves, not clean cel animation, not realistic, not anime, not painterly. The outer contour should be about 2.5-3 times thicker than a clean digital cel outline, while inner detail lines stay thinner and minimal.
Primary request: Draw Chaos Dice [Character ID/name], a [job/persona] who is a GOLEM, as [asset type].
Subject: a cute clay/stone golem with [body archetype], muted dark gray-brown earth body, dusty gray-mixed blue-green gem marks and stubby teal limbs, [head decoration choice]. It is a [job/persona]: wearing [simple clothing], holding/using [main prop], optional [one small secondary prop]. The golem silhouette must stay clearly visible under the outfit. Fill at least 95% of each body, arm, foot, clothing, and prop area with one flat matte solid color per part. Add only 2-3 broad soft low-contrast stains on the large body, placed irregularly with no lighting direction; they are faded-print color-density variation, not shadows. Add no shading to arms, feet, leaf, gems, tongs, or ribbon. Keep the body, arms, feet, clothes, props, and gems fully opaque after background removal.
Mood: [short mood phrase].
Composition/framing: [portrait/top-view/UI-standing framing rules].
Scene/backdrop: perfectly flat solid #00ff00 chroma-key background for background removal.
Constraints: one character only. No text, no watermark, no UI frame. No scenery. No cast shadow unless this is a UIStanding_Shadow asset. Background must be uniform #00ff00 with no gradient, texture, floor, or lighting variation. Do not use #00ff00 in the character. Only the background may become transparent; no transparent or semi-transparent pixels inside the character body, arms, feet, clothes, props, or gems. Remove smooth gradients, broad cel shading, airbrush shading, volume shading, edge highlights, rim light, reflected light, glossy highlights, metallic shine, white tong highlights, leaf highlights, nose highlights, bright teal limb reflections, apron center gradients, and all surface-wide texture filters. The transparent-edge pixels must touch dark ink-brown outline, never purple or magenta fringe. Avoid bright orange-brown body color, pure black, pure white, reflections, dense stone pattern, pebble pattern, cell pattern, mosaic pattern, paper grain, stippling, repeated noise, tiny dots, cracks, transparent body parts, extra eyes, and extra mouths.
```

## New Character Checklist

새 캐릭터를 그리기 전에 아래 항목을 먼저 정한다.

- Character ID.
- Display name.
- Combat role.
- Mood keyword.
- Body archetype.
- Head decoration: none, one leaf, two leaves, small nose/stub.
- Feet count and shape.
- Main outfit.
- Main prop.
- Optional secondary prop.
- One Chaos Dice detail.
- Required asset types.

생성 전 점검:

- 고렘으로 먼저 보이는가?
- 직업이 1초 안에 읽히는가?
- 큰 실루엣이 기존 캐릭터들과 너무 겹치지 않는가?
- 작은 크기에서도 얼굴 보석, 몸통, 대표 소품이 보이는가?
- 디테일이 기존 정제 콘셉트보다 과하지 않은가?
- 배경 제거를 방해하는 색이나 그림자가 없는가?

## Hard No List

아래 결과는 다시 생성한다.

- 인간, 동물, 로봇처럼 보이고 고렘으로 보이지 않는 캐릭터.
- 너무 사실적인 돌 질감.
- 균열, 파편, 먼지, 입자 효과.
- 몸통에 촘촘한 돌무늬, 자갈무늬, 세포무늬, 모자이크, 종이결, 점묘, 반복 노이즈, 작은 점이 들어간 이미지.
- 캐릭터 내부에 투명하거나 반투명한 부분이 있는 이미지.
- 매끄러운 디지털 셀 채색, 부드러운 그라데이션, 에어브러시 음영, 입체적인 볼륨 셰이딩이 보이는 이미지.
- 팔, 발, 잎, 보석, 집게, 리본에 명암이나 하이라이트가 들어간 이미지.
- 집게에 흰색 하이라이트 또는 금속 광택이 들어간 이미지.
- 앞치마 중앙에 밝은 그라데이션이 들어간 이미지.
- 외곽선이 얇거나 매끄러운 벡터 곡선처럼 보이는 이미지.
- 캐릭터 외곽에 보라색 또는 자홍색 테두리가 남은 이미지.
- 지나치게 무서운 몬스터 인상.
- 얇고 복잡한 선이 많은 일러스트.
- 팔다리가 길고 인간 비율에 가까운 형태.
- 모든 캐릭터가 같은 몸통과 같은 잎 장식을 공유하는 형태.
- 의상이나 장비가 몸통을 거의 전부 가려 고렘 종족성이 사라진 형태.
- 인간형 눈, 입, 눈썹이 있는 이미지. 소품, 장식, 로고에 별도의 눈, 입, 표정, 얼굴이 생긴 경우도 다시 생성한다.
- 배경, 바닥, UI 프레임, 글자, 워터마크가 포함된 이미지.
