using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// [G03] 삐용삐용! 도움이 필요해요! — 도움 연결 퍼즐 (지도 남서 · 안내센터)
//
//   도움이 필요한 상황 3개가 차례로 나오고, 흐린 밑그림 위에 조각 4개를 끌어다 맞춘다.
//   완성하면 역무원에게 도움을 요청하는 장면이 나온다.
//
//   파일:  G03HelpPuzzle.cs          상황 데이터 · 시작 · 장면 그리기
//          G03HelpPuzzle.Control.cs  조각 끌어 맞추기 + 힌트
// ─────────────────────────────────────────────────────────────────────────────
public partial class G03HelpPuzzle : MiniGame
{
    public override string Title => "도움이 필요한 친구를 돕자!";
    public override string Guide => "조각을 끌어서 알맞은 자리에 놓아요!";

    static readonly string[] Situations = { "보호자와 떨어졌어요", "넘어져서 다쳤어요", "물건이 선로에 떨어졌어요" };
    static readonly string[] Requests = { "보호자와 떨어졌어요.", "넘어져서 다쳤어요.", "물건이 선로에 떨어졌어요." };
    static readonly string[] Targets = { "역무원에게", "역무실의 역무원에게", "역무원에게" };
    static readonly string[] Rules =
    {
        "역무원에게 보호자와\n떨어졌다고 말해요.",
        "역무실에 가서\n다친 곳을 알려요.",
        "선로에 내려가지 말고\n역무원에게 알려요.",
    };

    static readonly Vector2 BoardPos = new Vector2(0, -20);
    static readonly Vector2 SceneSize = new Vector2(560, 420);
    static readonly Vector2 CellSize = new Vector2(280, 210);
    static readonly Vector2[] Scatter =
    {
        new Vector2(-690, 160), new Vector2(-600, -190), new Vector2(620, 170), new Vector2(700, -170)
    };

    class Piece
    {
        public int cell;
        public DragItem item;
        public RectTransform rt;
        public Vector2 home;
        public float homeRot;
        public bool placed;
        public Image face;
        public RectTransform side, shadow;
    }

    int puzzle;
    int completedCount;
    RectTransform board, ghost, colorScene, puzzleRoot;
    Text situationText;
    readonly List<Piece> pieces = new List<Piece>();
    int consecutiveFails;
    bool puzzleDone;

    /// <summary>게임 화면: 위쪽 상황 말풍선 + 퍼즐 판</summary>
    protected override void Build()
    {
        var bubble = DS.Flat(area, DS.Cream, new Vector2(0, 330), new Vector2(760, 96), 40, "Situation");
        situationText = UIKit.Label(bubble.transform, "", 42, DS.Brown);
        puzzleRoot = UIKit.Rect(area, "Puzzle").Stretch();
        BuildStars(3); // 완성한 그림 수
        BuildPuzzle();
    }

    Vector2 CellCenter(int cell)
    {
        int c = cell % 2, r = cell / 2;
        return new Vector2((c - 0.5f) * CellSize.x, (0.5f - r) * CellSize.y);
    }

    Vector2 CellAreaPos(int cell) => BoardPos + CellCenter(cell);

    /// <summary>현재 상황의 퍼즐 판과 조각을 새로 만듦</summary>
    void BuildPuzzle()
    {
        puzzleRoot.ClearChildren();
        pieces.Clear();
        ClearHints();
        NewProblem();
        puzzleDone = false;
        consecutiveFails = 0;
        situationText.text = $"{puzzle + 1}. {Situations[puzzle]}";
        SetStars(completedCount);

        // 2 × 2 흐린 밑그림
        var boardIm = UIKit.Box(puzzleRoot, Color.white, BoardPos, SceneSize + new Vector2(16, 16), 20, "Board");
        board = boardIm.rectTransform;
        UIKit.AddOutline(boardIm, Pal.Grey, new Vector2(3, -3));
        var ghostIm = UIKit.Img(board, Color.white, null, "GhostClip");
        ghostIm.rectTransform.Place(Vector2.zero, SceneSize);
        ghostIm.Add<RectMask2D>();
        ghost = BuildScene(ghostIm.rectTransform, puzzle);
        var gcg = ghost.Add<CanvasGroup>();
        gcg.alpha = 0.25f;
        // 칸 구분선
        UIKit.Box(board, Pal.Grey.A(0.7f), Vector2.zero, new Vector2(4, SceneSize.y), 1, "LineV");
        UIKit.Box(board, Pal.Grey.A(0.7f), Vector2.zero, new Vector2(SceneSize.x, 4), 1, "LineH");

        // 조각 4개 : 무작위 위치와 방향
        var spots = new List<Vector2>(Scatter);
        for (int i = 0; i < spots.Count; i++) { int j = Random.Range(i, spots.Count); (spots[i], spots[j]) = (spots[j], spots[i]); }
        for (int i = 0; i < 4; i++)
        {
            var p = new Piece { cell = i, home = spots[i], homeRot = Random.Range(-25f, 25f) };
            // 두꺼운 3D 퍼즐 조각: [바닥 그림자] + [옆면(두께)] + [그림 면(마스크)] + [윗면 광택]
            var holder = UIKit.Rect(puzzleRoot, "Piece" + i).Place(p.home, CellSize);
            var shadow = UIKit.Img(holder, new Color(0.1f, 0.15f, 0.3f, 0.25f), UIKit.Rounded, "PieceShadow");
            shadow.pixelsPerUnitMultiplier = 24f / 14f;
            shadow.rectTransform.Place(new Vector2(8, -18), CellSize);
            var side = UIKit.Img(holder, Pal.Hex("C3CAD4"), UIKit.Rounded, "PieceSide");
            side.pixelsPerUnitMultiplier = 24f / 14f;
            side.rectTransform.Place(new Vector2(0, -10), CellSize);
            UIKit.Shade(side, 0.7f);
            var im = UIKit.Img(holder, Color.white, UIKit.Rounded, "PieceFace");
            im.pixelsPerUnitMultiplier = 24f / 14f;
            im.rectTransform.Place(Vector2.zero, CellSize);
            im.raycastTarget = true;
            im.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var content = UIKit.Rect(im.transform, "Content");
            content.Place(-CellCenter(i), SceneSize);
            BuildScene(content, puzzle);
            var gloss = UIKit.Img(im.transform, new Color(1, 1, 1, 0.22f), null, "Gloss");
            gloss.rectTransform.Place(new Vector2(0, CellSize.y * 0.38f), new Vector2(CellSize.x, CellSize.y * 0.24f));
            p.face = im;
            p.side = side.rectTransform;
            p.shadow = shadow.rectTransform;
            p.rt = holder;
            p.rt.localRotation = Quaternion.Euler(0, 0, p.homeRot);
            p.item = holder.gameObject.AddComponent<DragItem>();
            p.item.id = i;
            p.item.onBegin = OnPieceBegin;
            p.item.onEnd = OnPieceDrop;
            pieces.Add(p);
        }

        if (guideMode) StartCoroutine(AutoComplete());
        else gm.Say(Situations[puzzle] + "!");
    }

    // ------------------------------------------------------------ 장면 그리기 (아트 리소스 전 임시)
    RectTransform BuildScene(RectTransform parent, int idx)
    {
        var s = UIKit.Rect(parent, "Scene").Place(Vector2.zero, SceneSize);
        switch (idx)
        {
            case 0: // 제복 입은 역무원에게 말하는 장면
            {
                Fill(s, Pal.Wall, 0.35f, 1f);
                Fill(s, Pal.Floor, 0f, 0.35f);
                var sign = UIKit.Box(s, Pal.Navy, new Vector2(-170, 160), new Vector2(160, 50), 10);
                UIKit.Label(sign.transform, "대합실", 26, Color.white);
                CharacterArt.BuildStaff(s, 270, CharacterArt.Left).anchoredPosition = new Vector2(110, -40);
                CharacterArt.Build(s, 170, -1, CharacterArt.Right, CharacterArt.KidTint, "Kid").anchoredPosition = new Vector2(-110, -90);
                Speech(s, new Vector2(-120, 80), "보호자와\n떨어졌어요");
                break;
            }
            case 1: // 역무실에서 다친 곳을 알리는 장면 (구급상자)
            {
                Fill(s, Pal.Hex("E3F4EC"), 0.35f, 1f);
                Fill(s, Pal.Hex("D9CBB2"), 0f, 0.35f);
                var sign = UIKit.Box(s, Pal.Navy, new Vector2(-170, 165), new Vector2(160, 50), 10);
                UIKit.Label(sign.transform, "역무실", 26, Color.white);
                var kit = UIKit.Box(s, Color.white, new Vector2(180, 130), new Vector2(110, 80), 10, "FirstAid");
                UIKit.AddOutline(kit, Pal.Red, new Vector2(3, -3));
                UIKit.Box(kit.transform, Pal.Red, Vector2.zero, new Vector2(16, 50), 2);
                UIKit.Box(kit.transform, Pal.Red, Vector2.zero, new Vector2(50, 16), 2);
                CharacterArt.BuildStaff(s, 250, CharacterArt.Left).anchoredPosition = new Vector2(90, -55);
                CharacterArt.Build(s, 160, -1, CharacterArt.Right, CharacterArt.KidTint, "Kid").anchoredPosition = new Vector2(-110, -95);
                break;
            }
            default: // 선로에 내려가지 않고 역무원에게 알리는 장면
            {
                Fill(s, Pal.Wall, 0.55f, 1f);
                Fill(s, Pal.Floor, 0.32f, 0.55f);
                Fill(s, Pal.Hex("6F6A66"), 0f, 0.32f);
                UIKit.Box(s, Pal.Yellow, new Vector2(0, -78), new Vector2(560, 10), 2, "SafetyLine");
                for (int i = 0; i < 9; i++) UIKit.Box(s, Pal.Hex("8A5A3B"), new Vector2(-250 + i * 62, -150), new Vector2(18, 120), 3, "Tie");
                UIKit.Box(s, Pal.Hex("C9CED6"), new Vector2(0, -120), new Vector2(560, 10), 2, "Rail");
                UIKit.Box(s, Pal.Hex("C9CED6"), new Vector2(0, -180), new Vector2(560, 10), 2, "Rail");
                UIKit.Dot(s, Pal.Red, new Vector2(150, -150), 44, "Ball");
                CharacterArt.Build(s, 150, -1, CharacterArt.Right, CharacterArt.KidTint, "Kid").anchoredPosition = new Vector2(-150, 40);
                UIKit.Box(s, Pal.Hex("FFD9B8"), new Vector2(-90, 40), new Vector2(40, 12), 6, "PointArm");
                CharacterArt.BuildStaff(s, 230, CharacterArt.Left).anchoredPosition = new Vector2(80, 60);
                Speech(s, new Vector2(-150, 160), "물건이\n떨어졌어요");
                break;
            }
        }
        return s;
    }

    /// <summary>장면 그림의 y0~y1 구간을 한 색으로 채움 (하늘·바닥 등)</summary>
    static void Fill(RectTransform s, Color c, float y0, float y1)
    {
        var im = UIKit.Img(s, c, null, "Fill");
        UIKit.Shade(im, 0.86f);
        im.rectTransform.anchorMin = new Vector2(0, y0);
        im.rectTransform.anchorMax = new Vector2(1, y1);
        im.rectTransform.sizeDelta = Vector2.zero;
    }

    /// <summary>장면 그림 위 작은 말풍선</summary>
    static void Speech(RectTransform s, Vector2 pos, string text)
    {
        var b = UIKit.Box(s, Color.white, pos, new Vector2(170, 84), 20, "Speech");
        UIKit.AddOutline(b, Pal.Grey, new Vector2(2, -2));
        UIKit.Txt(b.transform, text, 22, Pal.Text).rectTransform.Stretch(4, 4, 4, 4);
    }
}
