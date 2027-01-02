using System;
using System.Collections.Generic;
using UnityEngine;

namespace TimelineJam
{
    /// <summary>
    /// 一个关卡的全部展示内容：封面、规则、场景图、对白和状态文案。
    /// 规则数据在 LevelConfig，展示数据在这里；同一个 UI Prefab 换一份 Presentation 就能换故事外观。
    /// </summary>
    [CreateAssetMenu(fileName = "LevelPresentation", menuName = "TimelineJam/Level Presentation")]
    public class LevelPresentation : ScriptableObject
    {
        [Header("Identity")]
        public string levelId;

        [Header("Cover")]
        public string kicker = "山谷归途";
        public string coverTitle = "月亮落下之前";
        [TextArea] public string coverQuote = "“月亮落下之前，我想回到山那边。”";
        public Sprite coverSprite;

        [Header("Rules dialog")]
        public string rulesTitle = "月落前，穿过山谷";
        [TextArea(4, 10)] public string rulesBody;

        [Header("Stage sprites")]
        [Tooltip("固定的大背景底图，铺满屏幕并裁切；不随当前格变化。")]
        public Sprite ambientBackgroundSprite;
        public Sprite openingSprite;
        public Sprite endingWinSprite;
        public Sprite endingFailSprite;

        [Header("HUD labels")]
        public string hudTitle = "月亮落下之前";
        public string intentText = "唤醒巨人托桥 · 烧开荆棘门";
        public string routeStartLabel = "出发";
        public string routeEndLabel = "归途";
        public string observeLabel = "观察";
        public string slotPrefix = "第";
        public string slotSuffix = " 格";
        public string separator = " · ";
        public string openingBadge = "月升 · 出发";
        public string endingBadge = "月落 · 归途";
        public string successBadge = "渡过山谷";
        public string failureBadge = "未能渡过";
        public string openingLine = "月落前，唤醒守桥人，点燃门上的荆棘。";
        public string endingLine = "月亮沉入山谷。";

        [Header("HUD hints")]
        public string hintEdit = "拖动看变化 · 松手换位";
        public string hintPreview = "单独观察 · 旅人不在场";
        public string hintRun = "拖动进度条回看旅程";
        public string hintRetry = "拖动换位 · 再走一次";
        public string hintSuccessCalm = "试试风夜，火只能再燃一格";
        public string hintSuccessWindy = "风夜归途 · 已通关";

        [Header("Wind labels")]
        public string calmWindName = "静夜";
        public string windyWindName = "风夜";
        public string calmWindHint = "火燃两格";
        public string windyWindHint = "火燃一格";

        [Header("Item labels")]
        public string flowerLabel = "月花";
        public string fireLabel = "火种";
        public string bridgeLabel = "石桥";
        public string gateLabel = "荆棘门";

        [Header("Item hints in the HUD")]
        public string flowerInspectHint = "浇水后再过一格开放";
        public string fireInspectHintCalm = "取火后能走两格";
        public string fireInspectHintWindy = "取火后能走一格";

        [Header("Flower status")]
        public string flowerStatusNone = "尚未取得";
        public string flowerStatusSeed = "种子";
        public string flowerStatusBud = "含苞";
        public string flowerStatusOpening = "正在绽开";
        public string flowerStatusBloom = "盛开";
        public string flowerStatusGiven = "已赠给巨人";

        [Header("Fire status")]
        public string fireStatusNone = "尚未取得";
        public string fireStatusExtinguished = "熄灭";
        public string fireStatusUsed = "已烧开门";
        public string fireStatusLast = "最后一格";
        public string fireStatusRemainingPrefix = "剩 ";
        public string fireStatusRemainingSuffix = " 格";
        public string fireStatusAtAltarCalm = "还能走 两 格";
        public string fireStatusAtAltarWindy = "还能走 一 格";

        [Header("Ending status")]
        public string bridgeAsleep = "巨人沉睡";
        public string bridgeAwake = "巨人已醒";
        public string gateClosed = "门仍紧闭";
        public string gateOpen = "门已打开";

        [Header("Run event phrases")]
        public string seedSuccess = "旅人接住了月花的种子。";
        public string wellSuccess = "一滴井水，催出了小小的花苞。";
        public string wellNoSeed = "手中没有种子，井水从指缝间流走。";
        public string stoneSuccess = "花香飘进石缝，巨人睁开了眼。";
        public string stoneBudding = "巨人闻了闻，花苞还没有打开。";
        public string stoneDrySeed = "干燥的种子唤不醒巨人。";
        public string stoneNoItems = "巨人等着一朵月花。";
        public string stoneLate = "走过巨人身边，月花才开了。";
        public string fireSuccessCalm = "取到火种。它还能照亮接下来的两格。";
        public string fireSuccessWindy = "风刮起来了，火种只能再撑一格。";
        public string gateSuccess = "火苗攀上荆棘，门开了。";
        public string gateEmber = "旅人举起火把，只剩一缕青烟。";
        public string gateNoFire = "荆棘挡住了路，旅人手中没有火。";
        public string lateBloom = "走完这一格，月花开了。";
        public string lateFireExpire = "最后一点火星被风吹散了。";

        [Header("Ending result lines")]
        public string resultSuccess = "石桥托住了最后一束月光。旅人到家了。";
        public string resultNoWell = "种子没喝到井水，巨人还在沉睡。";
        public string resultNoStoneOrGate = "巨人还在沉睡，门上的荆棘也还在。";
        public string resultFlowerLate = "花开晚了。门已开，石桥仍在水下。";
        public string resultNeverWatered = "旅人见到巨人时，还没浇过花。";
        public string resultFireExpired = "桥已升起，火却在抵达门前熄灭了。";
        public string resultNoFireBeforeGate = "桥已升起，旅人经过门时还没取火。";

        [Header("Timeline visuals and text")]
        public List<LevelTimelinePresentation> timelines = new List<LevelTimelinePresentation>();

        public LevelTimelinePresentation FindTimeline(string timelineId)
        {
            if (timelines == null || string.IsNullOrEmpty(timelineId)) return null;
            for (int i = 0; i < timelines.Count; i++)
            {
                LevelTimelinePresentation entry = timelines[i];
                if (entry != null && entry.timelineId == timelineId) return entry;
            }
            return null;
        }
    }

    [Serializable]
    public class LevelTimelinePresentation
    {
        public string timelineId;
        public Sprite icon;
        public List<Sprite> stages = new List<Sprite>();
        public List<Sprite> windyStages = new List<Sprite>();
        public string arrivalLine;
        public List<string> inspectLines = new List<string>();
        public List<string> windyInspectLines = new List<string>();
    }
}
