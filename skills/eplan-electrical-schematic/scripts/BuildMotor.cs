using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Eplan.EplApi.Base;
using Eplan.EplApi.DataModel;
using Eplan.EplApi.DataModel.EObjects;
using Eplan.EplApi.DataModel.Graphics;
using Eplan.EplApi.DataModel.MasterData;
using Eplan.EplApi.EServices;
using Eplan.EplApi.HEServices;
using Align = Eplan.EplApi.DataModel.Graphics.TextBase.JustificationType;
#if EPLAN_LEGACY_2X
using PotType = Eplan.EplApi.DataModel.Pin.PotentialType;
#else
using PotType = Eplan.EplApi.Base.Enums.PinPotentialType;
#endif

/// <summary>
/// 三相异步电机正反转控制（MotorFwdRev_E2E）EPLAN 2022 原生生成器。
/// 用法: BuildMotor.exe <elk路径> <qa输出目录>
/// 页: /1 封面目录  /2 主回路  /3 控制回路(输出)  /4 PLC I/O  /5 器件清单  /6 端子排一览
/// </summary>
class Job
{
    static Project project;
    static SymbolLibrary iec, special;
    static string frameName = "GB_A3_002";
    static Dictionary<string, SymbolVariant> symCache = new Dictionary<string, SymbolVariant>();
    static HashSet<string> stripNames = new HashSet<string>();
    static StringBuilder log = new StringBuilder();
    static string logPath;

    static void L(string s)
    {
        log.AppendLine(s);
        try { if (!string.IsNullOrEmpty(logPath)) File.WriteAllText(logPath, log.ToString(), new UTF8Encoding(false)); } catch { }
    }

    static PointD P(double x, double y) { return new PointD(x, y); }
    static MultiLangString Zh(string s) { var m = new MultiLangString(); m.AddString(ISOCode.Language.L_zh_CN, s); return m; }

    static string FindFile(string[] roots, string pattern)
    {
        foreach (var r in roots)
        {
            if (!Directory.Exists(r)) continue;
            var hit = Directory.GetFiles(r, pattern, SearchOption.AllDirectories).FirstOrDefault();
            if (!string.IsNullOrEmpty(hit)) return hit;
        }
        throw new FileNotFoundException("未在 EPLAN 公共数据目录找到文件: " + pattern);
    }

    static SymbolVariant V(SymbolLibrary lib, string name, int variant)
    {
        string k = lib.Name + "/" + name + "/" + variant;
        if (!symCache.ContainsKey(k)) symCache[k] = new SymbolVariant(new Symbol(lib, name), variant);
        return symCache[k];
    }

    static void NoLabels(SymbolReference sr)
    {
        if (!sr.UseLocalPropertyPlacements) sr.SwitchLocalPropertyPlacements(true);
        foreach (var t in sr.PropertyPlacements) t.IsVisible = false;
    }

    static void ShowProp(SymbolReference sr, AnyPropertyId propId, double dx, double dy, double h, Align align, short color = 0)
    {
        var t = sr.PropertyPlacements.FirstOrDefault(k => k.DisplayedProperty == propId);
        if (t == null) { t = new PropertyPlacement(); t.Create(sr, propId); }
        if (t.IsDocked) t.UndockText();
        t.IsVisible = true;
        t.Rotation = 0;
        t.Height = h;
        t.Justification = align;
        t.Location = P(dx, dy);
        t.TextColorId = color;
    }

    static void ShowProp(SymbolReference sr, int propId, double dx, double dy, double h, Align align, short color = 0)
    {
        ShowProp(sr, (AnyPropertyId)propId, dx, dy, h, align, color);
    }

    static void ShowPins(Function f, double h = 1.55)
    {
        foreach (var t in f.PropertyPlacements.Where(k => k.DisplayedProperty.AsInt == 20028))
        {
            t.IsVisible = true;
            t.Height = h;
            t.TextColorId = 0;
        }
    }

    static void DrawText(Page pg, string s, double x, double y, double h, Align align = Align.MiddleLeft, short color = 0)
    {
        var t = new Text();
        t.Create(pg, s, h);
        t.Location = P(x, y);
        t.Justification = align;
        t.TextColorId = color;
    }

    static void DrawLine(Page pg, double x1, double y1, double x2, double y2, double w = 0.18, short color = 0)
    {
        var ln = new Line();
        ln.Create(pg, P(x1, y1), P(x2, y2));
        var pen = ln.Pen;
        pen.ColorId = color;
        pen.Width = w;
        ln.Pen = pen;
    }

    static void DrawRect(Page pg, double x1, double y1, double x2, double y2, double w = 0.25, short color = 0)
    {
        DrawLine(pg, x1, y1, x2, y1, w, color);
        DrawLine(pg, x2, y1, x2, y2, w, color);
        DrawLine(pg, x2, y2, x1, y2, w, color);
        DrawLine(pg, x1, y2, x1, y1, w, color);
    }

    static void SetTag(Page pg, Function f, string tag, bool forceVisible = false)
    {
        f.Name = "-" + tag;
        if (forceVisible) f.VisibleName = "-" + tag;
        else new NameService(pg).AdjustVisibleName(f);
    }

    static void AddPart(Function f, string partNr, string maker, string typeNr, string descr, string tech, uint qty = 1)
    {
        try
        {
            var art = project.Articles.FirstOrDefault(a => a.PartNr == partNr);
            if (art == null)
            {
                art = new Article();
                art.Create(project, partNr, "1");
                art.Properties.ARTICLE_MANUFACTURER = maker;
                art.Properties.ARTICLE_TYPENR = typeNr;
                art.Properties.ARTICLE_ORDERNR = typeNr;
                art.Properties.ARTICLE_DESCR1 = Zh(descr);
                art.Properties.ARTICLE_CHARACTERISTICS = Zh(tech);
            }
            f.AddArticleReference(partNr, "1", qty);
        }
        catch (Exception ex)
        {
            L("ADDPART_FAIL " + partNr + " | " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    static Function PlaceFn(Page pg, string tag, string sym, double x, double y, string pins, string desc,
        bool isMain = true, int variant = 0, double labelDx = -6.0, double labelDy = 1.4,
        Align labelAlign = Align.MiddleRight, bool forceVisible = false)
    {
        var f = new Function();
        f.Create(pg, V(iec, sym, variant));
        f.Location = P(x, y);
        SetTag(pg, f, tag, forceVisible);
        f.IsMainFunction = isMain;
        f.Properties.FUNC_ALLCONNECTIONDESIGNATIONS = pins;
        f.Properties.FUNC_TEXT = Zh(desc);
        NoLabels(f);
        ShowPins(f, 1.55);
        ShowProp(f, 20010, labelDx, labelDy, 2.75, labelAlign);
        return f;
    }

    static void PlaceRoute(Page pg, string sym, int v, double x, double y)
    {
        var o = new SymbolReference();
        o.Create(pg, V(special, sym, v));
        o.Location = P(x, y);
        if (sym != "CO") o.SymbolWiringType = SymbolReference.PointVariant.POINT_WIRING;
    }
    static void Corner(Page pg, double x, double y, int v) { PlaceRoute(pg, "CO", v, x, y); }
    static void Tee(Page pg, string sym, double x, double y, int v = 0) { PlaceRoute(pg, sym, v, x, y); }

    static void IncomingPot(Page pg, string name, double x, double y, PotType ptype)
    {
        var f = new PotentialDefinition();
        f.Create(pg, V(special, "PCP", 3));
        f.Location = P(x, y);
        f.PotentialName = name;
        f.Properties.POTENTIAL_TYPE = (int)ptype;
        NoLabels(f);
        DrawText(pg, name, x - 1.5, y + 2.6, 2.2, Align.MiddleLeft);
    }

    static InterruptionPoint PlaceBP(Page pg, string name, double x, double y, int variant, double labelDx, double labelDy, Align align)
    {
        var f = new InterruptionPoint();
        f.Create(pg, V(special, "BP", variant));
        f.Location = P(x, y);
        f.VisibleName = name;
        new NameService(pg).AdjustFullName(f);
        NoLabels(f);
        ShowProp(f, 20010, labelDx, labelDy, 2.25, align);
        ShowProp(f, Properties.InterruptionPoint.INTERRUPTIONPOINT_CROSSREFERENCE, labelDx, labelDy - 3.6, 1.85, align);
        return f;
    }

    static void PlaceTerminal(Page pg, string strip, string pin, double x, double y, bool horiz, bool showStripTag, bool isPE, string funcText)
    {
        var t = new Terminal();
        t.Create(pg, V(iec, "X2", horiz ? 1 : 0));
        t.Location = P(x, y);
        SetTag(pg, t, strip + ":" + pin);
        t.IsMainTerminal = true;
        if (isPE)
        {
            t.FunctionDefinition = project.FunctionDefinitionLibrary.FunctionDefinitions
                .First(z => z.Name.GetString(ISOCode.Language.L_en_US) == "PE terminal, 2 connection points");
        }
        NoLabels(t);
        if (horiz)
        {
            ShowProp(t, 20030, 1.6, 2.3, 1.85, Align.MiddleLeft);
            if (showStripTag) ShowProp(t, 20010, -1.2, 3.0, 2.2, Align.MiddleRight);
        }
        else
        {
            ShowProp(t, 20030, 1.7, 1.2, 1.85, Align.MiddleLeft);
            if (showStripTag) ShowProp(t, 20010, -3.4, 1.0, 2.25, Align.MiddleRight);
        }
        t.Properties.FUNC_TEXT = Zh(funcText);
        AddPart(t, isPE ? "PXC.3211822" : "PXC.3211814", "Phoenix Contact", isPE ? "PT 10-PE" : "PT 10", isPE ? "PE端子" : "标准直通端子", "10 mm²");

        if (stripNames.Add(strip))
        {
            var def = project.FunctionDefinitionLibrary.FunctionDefinitions
                .First(z => z.Name.GetString(ISOCode.Language.L_zh_CN) == "端子排定义"
                         || z.Name.GetString(ISOCode.Language.L_en_US) == "Terminal strip definition");
            var fn = new Function();
            fn.Create(project, def);
            fn.Name = "-" + strip;
            fn.IsMainFunction = true;
        }
    }

    static FunctionDefinition FdByName(string en, string zh)
    {
        foreach (var fd in project.FunctionDefinitionLibrary.FunctionDefinitions)
        {
            string e = "", z = "";
            try { e = fd.Name.GetString(ISOCode.Language.L_en_US) ?? ""; } catch { }
            try { z = fd.Name.GetString(ISOCode.Language.L_zh_CN) ?? ""; } catch { }
            if (e == en || z == zh) return fd;
        }
        return null;
    }

    /// <summary>PLC 连接点（多线）：PLCCP 符号，pin 在 (x, y+3) 向上</summary>
    static Function PlacePlc(Page pg, string addr, string fdEn, string fdZh, string funcText, string channel, string desig, double x, double y, bool boolType)
    {
        var f = new Function();
        f.Create(pg, V(special, "PLCCP", 0));
        f.Location = P(x, y);
        f.Name = "-A1";
        new NameService(pg).AdjustVisibleName(f);
        if (!string.IsNullOrEmpty(desig)) f.Properties.FUNC_ALLCONNECTIONDESIGNATIONS = desig;
        try
        {
            var fd = FdByName(fdEn, fdZh);
            if (fd != null) f.FunctionDefinition = fd;
        }
        catch (Exception ex) { L("FD_SET_FAIL " + addr + " " + ex.Message); }
        try { f.Properties.FUNC_PLCADDRESS = addr; } catch (Exception ex) { L("PLCADDR_FAIL " + addr + " " + ex.Message); }
        if (boolType)
        {
            try { f.Properties.FUNC_PLCDATATYPE = "BOOL"; } catch (Exception ex) { L("PLCDT_FAIL " + addr + " " + ex.Message); }
        }
        if (!string.IsNullOrEmpty(channel))
        {
            try { f.Properties.FUNC_PLCCHANNEL_DESIGNATION_MANUAL = channel; } catch (Exception ex) { L("PLCCH_FAIL " + addr + " " + ex.Message); }
        }
        f.Properties.FUNC_TEXT = Zh(funcText);
        return f;
    }

    static Page NewPage(int counter, DocumentTypeManager.DocumentType dt, string title)
    {
        var props = new PagePropertyList();
        props.PAGE_COUNTER = counter;
        var pg = new Page();
        pg.Create(project, dt, props);
        pg.Properties.PAGE_FORMPLOT = frameName;
        pg.Properties.PAGE_NOMINATIOMN = Zh(title);
        return pg;
    }

    // ------------------------------------------------------------------ 页 1
    static void BuildPage1()
    {
        var pg = NewPage(1, DocumentTypeManager.DocumentType.TitlePage, "封面与图纸目录");

        DrawRect(pg, 22, 220, 398, 276, 0.35);
        DrawRect(pg, 24, 222, 396, 274, 0.16);
        DrawText(pg, "三相异步电机正反转控制", 210, 258, 6.2, Align.MiddleCenter);
        DrawText(pg, "电 气 原 理 图 集", 210, 244, 4.4, Align.MiddleCenter);
        DrawText(pg, "MotorFwdRev_E2E  |  控制核心: SIMATIC S7-1200 CPU 1214C DC/DC/DC", 210, 234, 2.3, Align.MiddleCenter);
        DrawText(pg, "执行标准: GB/T 4728 / GB/T 5094(IEC 81346) / IEC 60617 / GB/T 5226.1", 210, 227, 2.2, Align.MiddleCenter);

        // 图纸目录
        DrawText(pg, "一、图纸目录", 22, 212, 3.2, Align.MiddleLeft);
        double[] lx = { 22, 52, 204 };
        string[,] rows = {
            { "页码", "图纸名称" },
            { "/1", "封面与图纸目录" },
            { "/2", "电气主回路原理图（QF1/KM1/KM2/FR/M1 及控制电源）" },
            { "/3", "控制回路原理图（急停/停止硬线链、KM1/KM2 线圈互锁、HL1~HL3）" },
            { "/4", "PLC I/O 接线图（CPU 1214C DI/DO、X3/X4 端子、24V 电源）" },
            { "/5", "器件清单（BOM）" },
            { "/6", "端子排一览表" }
        };
        int nRows = rows.GetLength(0);
        double rowH = 12.5;
        double yTop = 206, yBot = yTop - rowH * nRows;
        DrawRect(pg, lx[0], yBot, lx[2], yTop, 0.25);
        DrawLine(pg, lx[1], yBot, lx[1], yTop, 0.16);
        for (int i = 1; i < nRows; i++) DrawLine(pg, lx[0], yTop - rowH * i, lx[2], yTop - rowH * i, i == 1 ? 0.22 : 0.16);
        for (int r = 0; r < nRows; r++)
        {
            double yc = yTop - rowH * r - rowH / 2.0;
            DrawText(pg, rows[r, 0], (lx[0] + lx[1]) / 2.0, yc, 2.4, Align.MiddleCenter);
            DrawText(pg, rows[r, 1], lx[1] + 3, yc, 2.4, Align.MiddleLeft);
        }

        // 系统概况（右栏）
        DrawText(pg, "二、系统概况与技术参数", 216, 212, 3.2, Align.MiddleLeft);
        DrawRect(pg, 214, 106, 398, 206, 0.25);
        string[] notes = {
            "1. 电源: AC 380V/220V 50Hz 三相五线 (TN-S)  L1/L2/L3/N/PE",
            "2. 主回路: QF1(4P) -> KM1/KM2 换相 -> FR 热继电器 -> M1 三相异步电机",
            "3. 正反转: KM1 正转(L1-L2-L3 直通), KM2 反转(L1/L3 换相);",
            "   电气互锁: KM2 常闭辅助触点串入 KM1 线圈, KM1 常闭串入 KM2 线圈;",
            "   软件互锁由 PLC 程序实现(先停后反, 禁止直接切换).",
            "4. 控制电源: QF2(2P) -> GS1 AC/DC 24V -> L+(24V)/M(0V)",
            "5. 硬线安全链: L+ -> SB0 急停(NC) -> SB3 停止(NC) -> SAFE+",
            "   SAFE+ 供 PLC 输出电源 3L+; 急停/停止按下即切断全部输出.",
            "6. PLC: S7-1200 CPU 1214C DC/DC/DC (6ES7 214-1AG40-0XB0)",
            "   DI: I0.0 SB1正转 / I0.1 SB2反转 / I0.2 SB3停止 / I0.3 FR过载 / I0.4 SB0急停",
            "   DO: Q0.0 KM1 / Q0.1 KM2 / Q0.2 HL1正转 / Q0.3 HL2反转 / Q0.4 HL3故障",
            "7. 指示灯 HL1/HL2/HL3 由 PLC 输出 Q0.2~Q0.4 直接驱动(DC24V).",
            "8. 安全声明: 急停与互锁回路仅为建议实现, 必须经有资质人员评审后",
            "   方可用于真实设备; 本图集不替代安全认证与现场验收."
        };
        for (int i = 0; i < notes.Length; i++)
            DrawText(pg, notes[i], 218, 199 - i * 6.4, 2.15, Align.MiddleLeft);

        // 签审栏
        DrawRect(pg, 22, 36, 398, 54, 0.25);
        for (int i = 1; i < 4; i++) DrawLine(pg, 22 + i * 94, 36, 22 + i * 94, 54, 0.16);
        DrawLine(pg, 22, 45, 398, 45, 0.16);
        string[] sign = { "设计: EPLAN_DESIGNER", "校对:", "审核:", "批准:" };
        for (int i = 0; i < 4; i++) DrawText(pg, sign[i], 26 + i * 94, 49.5, 2.2, Align.MiddleLeft);
        DrawText(pg, "图号: MFRE-E2E-EL-01    版本: R1    软件: EPLAN Electric P8 2022.0.3", 26, 40.5, 2.2, Align.MiddleLeft);
        DrawText(pg, "说明: 本图集为设计建议稿, 未经工程签审不得直接用于施工。", 26, 30, 2.1, Align.MiddleLeft);
    }

    // ------------------------------------------------------------------ 页 2
    static void BuildPage2()
    {
        var pg = NewPage(2, DocumentTypeManager.DocumentType.Circuit, "电气主回路原理图");

        DrawText(pg, "电气主回路", 18, 276, 3.8, Align.MiddleLeft);
        DrawText(pg, "AC 380 V / 220 V  50 Hz  三相五线 (TN-S)", 60, 276, 2.6, Align.MiddleLeft);
        DrawText(pg, "相色: L1 黄  L2 绿  L3 红  N 蓝  PE 黄绿  DC24V+ 红  DC0V 蓝", 220, 276, 2.15, Align.MiddleLeft);

        double[] yBus = { 256, 248, 240, 232 };
        string[] busNames = { "L1", "L2", "L3", "N" };
        var busTypes = new[] { PotType.L, PotType.L, PotType.L, PotType.N };
        for (int i = 0; i < 4; i++)
        {
            IncomingPot(pg, busNames[i], 20, yBus[i], busTypes[i]);
            PlaceTerminal(pg, "X1", i < 3 ? (i + 1).ToString() : "N", 36, yBus[i], true, i == 0, false, "总电源进线");
        }
        const double yPE = 100;
        IncomingPot(pg, "PE", 20, yPE, PotType.PE);
        PlaceTerminal(pg, "X1", "PE", 36, yPE, true, true, true, "保护接地排");

        // 进线到 QF1（水平 4 极）
        for (int i = 0; i < 4; i++)
        {
            DrawLine(pg, 22, yBus[i], 34, yBus[i], 0.25);
            DrawLine(pg, 38, yBus[i], 52, yBus[i], 0.25);
        }
        var qf1 = PlaceFn(pg, "QF1", "FA4", 56, 256, "7;8;5;6;3;4;1;2", "总电源断路器", true, 1, 0, 10.5, Align.MiddleCenter);
        AddPart(qf1, "MCB-4P-C16", "正泰 CHINT", "DZ47-63 C16/4P", "小型断路器 4P", "C16 / 4P / AC400V");
        DrawText(pg, "DZ47-63 C16/4P", 56, 217.5, 2.2, Align.MiddleCenter);

        // QF1 出线母线
        DrawLine(pg, 60, 256, 316, 256, 0.25);   // L1 -> 控制电源
        DrawLine(pg, 60, 248, 152, 248, 0.25);   // L2
        DrawLine(pg, 60, 240, 144, 240, 0.25);   // L3
        DrawLine(pg, 60, 232, 332, 232, 0.25);   // N

        // KM1 / KM2 进线
        Tee(pg, "TLRU", 104, 256, 0); DrawLine(pg, 104, 256, 104, 168, 0.25);
        Tee(pg, "TLRU", 112, 248, 0); DrawLine(pg, 112, 248, 112, 168, 0.25);
        Tee(pg, "TLRU", 120, 240, 0); DrawLine(pg, 120, 240, 120, 168, 0.25);
        Tee(pg, "TLRU", 160, 256, 0); DrawLine(pg, 160, 256, 160, 168, 0.25);
        Corner(pg, 152, 248, 3); DrawLine(pg, 152, 248, 152, 168, 0.25);
        Corner(pg, 144, 240, 3); DrawLine(pg, 144, 240, 144, 168, 0.25);

        // KM1 正转（L1-L2-L3 直通）
        var km1 = PlaceFn(pg, "KM1", "SL3", 104, 164, "1/L1;2/T1;3/L2;4/T2;5/L3;6/T3", "正转接触器主触点", false, 0, -7.0, 1.4, Align.MiddleRight);
        ShowProp(km1, Properties.Function.FUNC_CROSSREFERENCE, -7.0, -2.0, 1.85, Align.MiddleRight);
        AddPart(km1, "CONT-CJX2-0910Z", "正泰 CHINT", "CJX2-0910Z DC24V", "交流接触器", "9A / AC380V / DC24V 线圈");
        // KM2 反转（L1/L3 换相）
        var km2 = PlaceFn(pg, "KM2", "SL3", 144, 164, "1/L1;2/T1;3/L2;4/T2;5/L3;6/T3", "反转接触器主触点", false, 0, -7.0, -9.0, Align.MiddleRight);
        ShowProp(km2, Properties.Function.FUNC_CROSSREFERENCE, -7.0, -12.4, 1.85, Align.MiddleRight);
        AddPart(km2, "CONT-CJX2-0910Z", "正泰 CHINT", "CJX2-0910Z DC24V", "交流接触器", "9A / AC380V / DC24V 线圈");

        DrawText(pg, "KM1 正转", 104, 186, 2.4, Align.MiddleCenter);
        DrawText(pg, "KM2 反转(换相)", 152, 186, 2.4, Align.MiddleCenter);

        // 输出汇流（U/V/W）
        // U: KM1 104 -> KM2 144, y=148
        DrawLine(pg, 104, 160, 104, 148, 0.25);
        Corner(pg, 104, 148, 1);
        DrawLine(pg, 104, 148, 170, 148, 0.25);
        Tee(pg, "TLRO", 144, 148, 0); DrawLine(pg, 144, 160, 144, 148, 0.25);
        Corner(pg, 170, 148, 3); DrawLine(pg, 170, 148, 170, 130, 0.25);
        // V: KM1 112 -> KM2 152, y=152
        DrawLine(pg, 112, 160, 112, 152, 0.25);
        Corner(pg, 112, 152, 1);
        DrawLine(pg, 112, 152, 178, 152, 0.25);
        Tee(pg, "TLRO", 152, 152, 0); DrawLine(pg, 152, 160, 152, 152, 0.25);
        Corner(pg, 178, 152, 3); DrawLine(pg, 178, 152, 178, 130, 0.25);
        // W: KM1 120 -> KM2 160, y=156
        DrawLine(pg, 120, 160, 120, 156, 0.25);
        Corner(pg, 120, 156, 1);
        DrawLine(pg, 120, 156, 186, 156, 0.25);
        Tee(pg, "TLRO", 160, 156, 0); DrawLine(pg, 160, 160, 160, 156, 0.25);
        Corner(pg, 186, 156, 3); DrawLine(pg, 186, 156, 186, 130, 0.25);

        // FR 热继电器
        var fr = PlaceFn(pg, "FR", "FT3", 170, 126, "1/L1;2/T1;3/L2;4/T2;5/L3;6/T3", "热继电器", true, 0, -6.5, 1.4, Align.MiddleRight);
        foreach (int p in new[] { 1, 3, 5 }) fr.Properties.FUNC_LOGDEF_TYPE[p] = (int)Pin.ConnPointType.Wireing;
        AddPart(fr, "FR-JR36-20", "正泰 CHINT", "JR36-20 7.5~11A", "热继电器", "7.5~11A 三相");

        // FR 出线到 X2 端子
        DrawLine(pg, 170, 122, 170, 86, 0.25);
        DrawLine(pg, 178, 122, 178, 86, 0.25);
        DrawLine(pg, 186, 122, 186, 86, 0.25);
        // PE 母线到 X2:PE
        DrawLine(pg, 38, yPE, 194, yPE, 0.25);
        Corner(pg, 194, yPE, 3); DrawLine(pg, 194, yPE, 194, 86, 0.25);

        PlaceTerminal(pg, "X2", "1", 170, 84, false, true, false, "电机出线 U");
        PlaceTerminal(pg, "X2", "2", 178, 84, false, false, false, "电机出线 V");
        PlaceTerminal(pg, "X2", "3", 186, 84, false, false, false, "电机出线 W");
        PlaceTerminal(pg, "X2", "PE", 194, 84, false, false, true, "电机 PE");

        DrawLine(pg, 170, 82, 170, 56, 0.25);
        DrawLine(pg, 178, 82, 178, 56, 0.25);
        DrawLine(pg, 186, 82, 186, 56, 0.25);
        DrawLine(pg, 194, 82, 194, 56, 0.25);

        var m1 = PlaceFn(pg, "M1", "M3_1", 170, 48, "U1;V1;W1;PE", "三相异步电动机", true, 0, -6.0, 0, Align.MiddleRight);
        AddPart(m1, "M-Y2-90L-4", "通用", "Y2-90L-4 1.5kW", "三相异步电动机", "1.5 kW / 380 V / 4 极");
        DrawText(pg, "Y2-90L-4  1.5kW  380V", 170, 32, 2.2, Align.MiddleCenter);
        DrawText(pg, "-W1  YJV-4x4 mm²", 198, 68, 2.0, Align.MiddleLeft);

        // ---------------- 控制电源 QF2 + GS1 ----------------
        DrawText(pg, "控制电源回路 (DC 24V)", 300, 276, 2.6, Align.MiddleCenter);
        Corner(pg, 316, 256, 3); DrawLine(pg, 316, 256, 316, 204, 0.25);
        Corner(pg, 332, 232, 3); DrawLine(pg, 332, 232, 332, 204, 0.25);

        var qf2 = PlaceFn(pg, "QF2", "FA2", 316, 200, "1;2;3;4", "控制电源断路器", true, 0, -6.0, 1.4, Align.MiddleRight);
        AddPart(qf2, "MCB-2P-C6", "正泰 CHINT", "DZ47-63 C6/2P", "小型断路器 2P", "C6 / 2P");
        DrawText(pg, "DZ47-63 C6/2P", 340, 196, 2.1, Align.MiddleLeft);

        DrawLine(pg, 316, 196, 316, 168, 0.25);
        DrawLine(pg, 332, 196, 332, 168, 0.25);

        var gs1 = PlaceFn(pg, "GS1", "G22", 316, 160, "L;L+;N;M", "开关电源 AC/DC 24V", true, 0, -6.5, 1.4, Align.MiddleRight);
        AddPart(gs1, "PSU-LRS-120-24", "MEAN WELL 明纬", "LRS-120-24", "开关电源", "AC220V / DC24V 5A");
        DrawText(pg, "LRS-120-24 DC24V/5A", 336, 152, 2.1, Align.MiddleLeft);

        // L+ -> BP(270,136)  /  M -> BP(380,120)
        DrawLine(pg, 316, 152, 316, 136, 0.25);
        Corner(pg, 316, 136, 2);
        DrawLine(pg, 270, 136, 316, 136, 0.25);
        PlaceBP(pg, "L+", 270, 136, 0, -3.2, 2.0, Align.MiddleRight);

        DrawLine(pg, 332, 152, 332, 120, 0.25);
        Corner(pg, 332, 120, 1);
        DrawLine(pg, 332, 120, 380, 120, 0.25);
        PlaceBP(pg, "M", 380, 120, 0, 3.0, 2.0, Align.MiddleLeft);

        // 线号/电位标注
        DrawText(pg, "L1", 62, 258.4, 1.75, Align.MiddleLeft);
        DrawText(pg, "L2", 62, 250.4, 1.75, Align.MiddleLeft);
        DrawText(pg, "L3", 62, 242.4, 1.75, Align.MiddleLeft);
        DrawText(pg, "N", 62, 234.4, 1.75, Align.MiddleLeft);
        DrawText(pg, "U", 172.5, 112, 1.75, Align.MiddleLeft);
        DrawText(pg, "V", 180.5, 112, 1.75, Align.MiddleLeft);
        DrawText(pg, "W", 188.5, 112, 1.75, Align.MiddleLeft);
        DrawText(pg, "PE", 40, 102.4, 1.75, Align.MiddleLeft);
        DrawText(pg, "24V+", 272, 138.4, 1.75, Align.MiddleLeft);
        DrawText(pg, "0V", 350, 122.4, 1.75, Align.MiddleLeft);
    }

    // ------------------------------------------------------------------ 页 3
    static void BuildPage3()
    {
        var pg = NewPage(3, DocumentTypeManager.DocumentType.Circuit, "控制回路原理图");

        DrawText(pg, "控制回路 (DC 24V) — 硬线安全链 / 接触器线圈互锁 / 运行与故障指示", 18, 276, 3.6, Align.MiddleLeft);
        DrawText(pg, "急停 SB0 与停止 SB3 常闭触点串入 SAFE+，SAFE+ 作为 PLC 输出电源 3L+；KM1/KM2 线圈串接对方常闭辅助触点实现电气互锁", 18, 270, 2.1, Align.MiddleLeft);

        const double yTop = 252, yBot = 76;
        PlaceBP(pg, "L+", 36, yTop, 0, -2.6, 2.0, Align.MiddleRight);
        PlaceBP(pg, "M", 36, yBot, 0, -2.6, 2.0, Align.MiddleRight);

        // L+ 母线到 x=96（安全链首列）
        DrawLine(pg, 36, yTop, 96, yTop, 0.25);
        Corner(pg, 96, yTop, 3);
        // M 母线
        DrawLine(pg, 36, yBot, 350, yBot, 0.25);

        // ---- 列1: 硬线安全链 SB0 -> SB3 -> SAFE+
        DrawLine(pg, 96, yTop, 96, 214, 0.25);
        var sb0 = PlaceFn(pg, "SB0", "SONOT2", 96, 210, "11;12", "急停按钮(安全相关)", true, 0, -13.0, 1.4, Align.MiddleRight);
        AddPart(sb0, "PB-ESTOP-LAY37", "正泰 CHINT", "LAY37-02ZS", "急停按钮", "2NC 自锁旋转复位");
        DrawLine(pg, 96, 206, 96, 164, 0.25);
        var sb3 = PlaceFn(pg, "SB3", "SOD", 96, 160, "11;12", "停止按钮", true, 0, -10.5, 1.4, Align.MiddleRight);
        AddPart(sb3, "PB-LAY37-02", "正泰 CHINT", "LAY37-02", "按钮", "2NC");
        DrawLine(pg, 96, 156, 96, 140, 0.25);
        Corner(pg, 96, 140, 1);
        DrawLine(pg, 96, 140, 120, 140, 0.25);
        PlaceBP(pg, "SAFE+", 120, 140, 0, 2.8, 1.2, Align.MiddleLeft);
        DrawText(pg, "① 硬线安全链", 96, 264, 2.6, Align.MiddleCenter);
        DrawText(pg, "急停/停止按下 → SAFE+ 失电 → 全部输出切断", 60, 112, 2.0, Align.MiddleLeft);

        // ---- 列2: KM1 线圈支路 (BP Q0.0 -> KM2 常闭互锁 -> KM1 线圈 -> M)
        double c2 = 150, c3 = 200, c4 = 250, c5 = 300, c6 = 350;
        PlaceBP(pg, "Q0.0", c2 - 8, 240, 0, -2.6, 1.4, Align.MiddleRight);
        DrawLine(pg, c2 - 8, 240, c2, 240, 0.25);
        Corner(pg, c2, 240, 3);
        DrawLine(pg, c2, 240, c2, 214, 0.25);
        var km2nc = PlaceFn(pg, "KM2", "O", c2, 210, "21;22", "KM2 常闭辅助(互锁)", false, 0, -6.0, 1.4, Align.MiddleRight, true);
        ShowProp(km2nc, Properties.Function.FUNC_CROSSREFERENCE, -6.0, -2.0, 1.85, Align.MiddleRight);
        DrawLine(pg, c2, 206, c2, 100, 0.25);
        var km1coil = PlaceFn(pg, "KM1", "K", c2, 96, "A1;A2", "正转接触器线圈", true, 0, -6.5, 1.4, Align.MiddleRight);
        AddPart(km1coil, "CONT-CJX2-0910Z", "正泰 CHINT", "CJX2-0910Z DC24V", "交流接触器", "9A / AC380V / DC24V 线圈");
        DrawLine(pg, c2, 92, c2, yBot, 0.25);
        Tee(pg, "TLRO", c2, yBot, 0);

        // ---- 列3: KM2 线圈支路 (BP Q0.1 -> KM1 常闭互锁 -> KM2 线圈 -> M)
        PlaceBP(pg, "Q0.1", c3 - 8, 240, 0, -2.6, 1.4, Align.MiddleRight);
        DrawLine(pg, c3 - 8, 240, c3, 240, 0.25);
        Corner(pg, c3, 240, 3);
        DrawLine(pg, c3, 240, c3, 214, 0.25);
        var km1nc = PlaceFn(pg, "KM1", "O", c3, 210, "21;22", "KM1 常闭辅助(互锁)", false, 0, -6.0, 1.4, Align.MiddleRight, true);
        ShowProp(km1nc, Properties.Function.FUNC_CROSSREFERENCE, -6.0, -2.0, 1.85, Align.MiddleRight);
        DrawLine(pg, c3, 206, c3, 100, 0.25);
        var km2coil = PlaceFn(pg, "KM2", "K", c3, 96, "A1;A2", "反转接触器线圈", true, 0, -6.5, 1.4, Align.MiddleRight);
        AddPart(km2coil, "CONT-CJX2-0910Z", "正泰 CHINT", "CJX2-0910Z DC24V", "交流接触器", "9A / AC380V / DC24V 线圈");
        DrawLine(pg, c3, 92, c3, yBot, 0.25);
        Tee(pg, "TLRO", c3, yBot, 0);

        // ---- 列4~6: HL1 / HL2 / HL3
        string[] lampTags = { "HL1", "HL2", "HL3" };
        string[] lampBp = { "Q0.2", "Q0.3", "Q0.4" };
        string[] lampDesc = { "正转运行指示", "反转运行指示", "故障指示" };
        string[] lampPart = { "AD16-22D/G DC24V", "AD16-22D/Y DC24V", "AD16-22D/R DC24V" };
        double[] cols = { c4, c5, c6 };
        for (int i = 0; i < 3; i++)
        {
            double cx = cols[i];
            PlaceBP(pg, lampBp[i], cx - 8, 240, 0, -2.6, 1.4, Align.MiddleRight);
            DrawLine(pg, cx - 8, 240, cx, 240, 0.25);
            Corner(pg, cx, 240, 3);
            DrawLine(pg, cx, 240, cx, 100, 0.25);
            var hl = PlaceFn(pg, lampTags[i], "HRL", cx, 96, "X1;X2", lampDesc[i], true, 0, -6.5, 1.4, Align.MiddleRight);
            AddPart(hl, "LAMP-" + lampTags[i], "正泰 CHINT", lampPart[i], "指示灯", "DC24V");
            DrawLine(pg, cx, 92, cx, yBot, 0.25);
            if (i < 2) Tee(pg, "TLRO", cx, yBot, 0);
            else Corner(pg, cx, yBot, 2);
        }

        DrawText(pg, "② 接触器线圈与电气互锁", 175, 264, 2.6, Align.MiddleCenter);
        DrawText(pg, "③ 运行/故障指示灯", 300, 264, 2.6, Align.MiddleCenter);
        DrawText(pg, "注: 线圈与指示灯均由 PLC 输出 (Q0.0~Q0.4) 驱动，经 X4 端子转接，见 /4。", 18, 44, 2.05, Align.MiddleLeft);
        DrawText(pg, "注: KM1/KM2 主触点见 /2；KM1/KM2 常闭辅助触点为电气互锁，禁止省略。", 18, 38, 2.05, Align.MiddleLeft);
        DrawText(pg, "安全提示: 急停(SB0)与互锁回路为建议实现，必须经有资质人员评审确认后方可用于真实设备。", 18, 32, 2.05, Align.MiddleLeft);
    }

    // ------------------------------------------------------------------ 页 4
    static void BuildPage4()
    {
        var pg = NewPage(4, DocumentTypeManager.DocumentType.Circuit, "PLC I/O 接线图");

        DrawText(pg, "PLC I/O 接线图 — SIMATIC S7-1200 CPU 1214C DC/DC/DC (6ES7 214-1AG40-0XB0)", 18, 276, 3.4, Align.MiddleLeft);
        DrawText(pg, "输入 DI: 按钮/热继电器经 X3 端子接入；输出 DO: 经 X4 端子送至 /3 控制回路；SAFE+ 为 PLC 输出电源 3L+", 18, 270, 2.05, Align.MiddleLeft);

        // ---- PLC 主功能（PLC 盒子），使 15 个 PLC 连接点成为其辅功能
        var plcBox = new Function();
        plcBox.Create(pg, V(special, "PLCC", 0));
        plcBox.Location = P(196, 210);
        plcBox.Name = "-A1";
        new NameService(pg).AdjustVisibleName(plcBox);
        plcBox.IsMainFunction = true;
        plcBox.Properties.FUNC_TEXT = Zh("SIMATIC S7-1200 CPU 1214C DC/DC/DC 6ES7 214-1AG40-0XB0");
        try
        {
            var fdBox = FdByName("PLC box", "PLC 盒子");
            if (fdBox != null) plcBox.FunctionDefinition = fdBox;
        }
        catch (Exception ex) { L("PLCBOX_FD_FAIL=" + ex.Message); }
        NoLabels(plcBox);
        DrawText(pg, "SIMATIC S7-1200", 196, 232, 2.4, Align.MiddleCenter);
        DrawText(pg, "CPU 1214C DC/DC/DC", 196, 227, 2.2, Align.MiddleCenter);
        DrawText(pg, "6ES7 214-1AG40-0XB0", 196, 222, 2.2, Align.MiddleCenter);

        // ---- DI 行
        double[] diY = { 245, 220, 195, 170, 145 };
        string[] diAddr = { "I0.0", "I0.1", "I0.2", "I0.3", "I0.4" };
        string[] diDev = { "SB1", "SB2", "SB3", "FR", "SB0" };
        string[] diSym = { "SSD", "SSD", "SOD", "O", "SOD" };
        string[] diPin = { "13;14", "13;14", "21;22", "95;96", "21;22" };
        string[] diDesc = { "正转启动按钮(NO)", "反转启动按钮(NO)", "停止按钮(NC)", "热继电器过载(NC)", "急停按钮第二常闭(NC,安全相关)" };
        string[] diText = { "正转启动 SB1", "反转启动 SB2", "停止 SB3", "FR 过载", "急停 SB0" };

        for (int i = 0; i < 5; i++)
        {
            double y = diY[i];
            PlaceBP(pg, "L+", 50, y, 0, -2.6, 1.8, Align.MiddleRight);
            DrawLine(pg, 50, y, 76, y, 0.25);
            var f = PlaceFn(pg, diDev[i], diSym[i], 80, y, diPin[i], diDesc[i], i != 3 && i != 4 && i != 2, 1, 0, 5.0, Align.MiddleCenter);
            if (i == 3) { /* FR 辅助触点，主功能为 /2 的 FT3 */ }
            if (i == 2 || i == 4) { /* SB3/SB0 第二常闭，主功能在 /3 */ }
            DrawLine(pg, 84, y, 108, y, 0.25);
            PlaceTerminal(pg, "X3", (i + 1).ToString(), 110, y, true, i == 0, false, "DI 端子 " + diAddr[i]);
            DrawLine(pg, 112, y, 150, y, 0.25);
            PlacePlc(pg, diAddr[i], "PLC connection point, DI", "PLC 连接点,数字输入", diText[i], (i + 1).ToString(), (i + 1).ToString(), 150, y - 3, true);
        }
        DrawText(pg, "DI 输入回路 (经 X3 端子)", 100, 262, 2.6, Align.MiddleCenter);

        // ---- DO 行
        double[] doY = { 245, 220, 195, 170, 145 };
        string[] doAddr = { "Q0.0", "Q0.1", "Q0.2", "Q0.3", "Q0.4" };
        string[] doText = { "KM1 正转接触器", "KM2 反转接触器", "HL1 正转指示", "HL2 反转指示", "HL3 故障指示" };
        for (int i = 0; i < 5; i++)
        {
            double y = doY[i];
            PlacePlc(pg, doAddr[i], "PLC connection point, DO", "PLC 连接点,数字输出", doText[i], (i + 6).ToString(), (i + 6).ToString(), 250, y - 3, true);
            DrawLine(pg, 250, y, 288, y, 0.25);
            PlaceTerminal(pg, "X4", (i + 1).ToString(), 290, y, true, i == 0, false, "DO 端子 " + doAddr[i]);
            DrawLine(pg, 292, y, 330, y, 0.25);
            PlaceBP(pg, doAddr[i], 330, y, 0, 3.0, 1.8, Align.MiddleLeft);
        }
        DrawText(pg, "DO 输出回路 (经 X4 端子送至 /3)", 290, 262, 2.6, Align.MiddleCenter);

        // ---- 电源与公共端
        double[] pwY = { 118, 103, 88, 73, 58 };
        string[] pwBp = { "L+", "M", "SAFE+", "M", "M" };
        string[] pwAddr = { "L+", "M", "3L+", "3M", "1M" };
        string[] pwFdEn = { "PLC connection point, PLC PS (+)", "PLC connection point, PLC PS (M)", "PLC connection point, PLC PS (+)", "PLC connection point, PLC PS (M)", "PLC connection point, PLC PS (M)" };
        string[] pwFdZh = { "PLC 连接点,PLC 电源 (+)", "PLC 连接点,PLC 电源 (M)", "PLC 连接点,PLC 电源 (+)", "PLC 连接点,PLC 电源 (M)", "PLC 连接点,PLC 电源 (M)" };
        string[] pwText = { "CPU 电源 L+ (DC24V)", "CPU 电源 M (0V)", "DO 电源 3L+ (来自 SAFE+)", "DO 公共端 3M (0V)", "DI 公共端 1M (0V)" };
        for (int i = 0; i < 5; i++)
        {
            double y = pwY[i];
            PlaceBP(pg, pwBp[i], 50, y, 0, -2.6, 1.8, Align.MiddleRight);
            DrawLine(pg, 50, y, 150, y, 0.25);
            PlacePlc(pg, pwAddr[i], pwFdEn[i], pwFdZh[i], pwText[i], "", pwAddr[i], 150, y - 3, false);
        }
        DrawText(pg, "PLC 电源与公共端", 100, 130, 2.6, Align.MiddleCenter);

        DrawText(pg, "注: PLC 输出为晶体管源型(DC/DC/DC)，Q 点输出 DC24V；3L+ 经 SAFE+ 供电，急停或停止按下即切断全部输出。", 18, 40, 2.0, Align.MiddleLeft);
        DrawText(pg, "注: 1M/3M 接 0V；CPU 电源 L+/M 由 /2 的 GS1 提供。DI 通道号与地址见通道代号。", 18, 34, 2.0, Align.MiddleLeft);
        DrawText(pg, "安全提示: SB0 急停与互锁为建议实现，须经人工评审；本页 I/O 地址与 PLC 程序 DB 映射必须逐条一致。", 18, 28, 2.0, Align.MiddleLeft);
    }

    // ------------------------------------------------------------------ 表格页通用
    static void DrawTable(Page pg, double x0, double yTop, double[] colW, double rowH, string[] headers, List<string[]> rows, double hHead, double hCell)
    {
        double totalW = colW.Sum();
        int n = rows.Count + 1;
        double yBot = yTop - rowH * n;
        DrawRect(pg, x0, yBot, x0 + totalW, yTop, 0.3);
        double x = x0;
        for (int c = 0; c < colW.Length; c++)
        {
            x += colW[c];
            if (c < colW.Length - 1) DrawLine(pg, x, yBot, x, yTop, 0.16);
        }
        DrawLine(pg, x0, yTop - rowH, x0 + totalW, yTop - rowH, 0.25);
        for (int r = 1; r < n; r++) DrawLine(pg, x0, yTop - rowH * (r + 1), x0 + totalW, yTop - rowH * (r + 1), 0.16);
        // header
        double xx = x0;
        for (int c = 0; c < colW.Length; c++)
        {
            DrawText(pg, headers[c], xx + colW[c] / 2.0, yTop - rowH / 2.0, hHead, Align.MiddleCenter);
            xx += colW[c];
        }
        for (int r = 0; r < rows.Count; r++)
        {
            double yc = yTop - rowH * (r + 1) - rowH / 2.0;
            xx = x0;
            for (int c = 0; c < colW.Length; c++)
            {
                DrawText(pg, rows[r][c], xx + 1.5, yc, hCell, Align.MiddleLeft);
                xx += colW[c];
            }
        }
    }

    // ------------------------------------------------------------------ 页 5 器件清单
    static void BuildPage5()
    {
        var pg = NewPage(5, DocumentTypeManager.DocumentType.TitlePage, "器件清单(BOM)");
        DrawText(pg, "器件清单 (BOM)", 18, 276, 3.6, Align.MiddleLeft);
        DrawText(pg, "项目: MotorFwdRev_E2E  |  三相异步电机正反转控制  |  版本 R1", 18, 269, 2.1, Align.MiddleLeft);

        string[] headers = { "序号", "位号", "名称", "型号/规格", "数量", "单位", "制造商", "备注" };
        double[] colW = { 14, 26, 46, 84, 16, 14, 60, 112 };
        var rows = new List<string[]>();
        rows.Add(new[] { "1", "-QF1", "小型断路器", "DZ47-63 C16/4P", "1", "只", "正泰 CHINT", "总电源保护 AC400V 4P" });
        rows.Add(new[] { "2", "-QF2", "小型断路器", "DZ47-63 C6/2P", "1", "只", "正泰 CHINT", "控制电源保护 AC220V 2P" });
        rows.Add(new[] { "3", "-KM1", "交流接触器", "CJX2-0910Z DC24V", "1", "只", "正泰 CHINT", "正转；主触点3极+1NC辅助" });
        rows.Add(new[] { "4", "-KM2", "交流接触器", "CJX2-0910Z DC24V", "1", "只", "正泰 CHINT", "反转；主触点3极+1NC辅助(互锁)" });
        rows.Add(new[] { "5", "-FR", "热继电器", "JR36-20 7.5~11A", "1", "只", "正泰 CHINT", "三相过载保护，1NC(95/96)信号" });
        rows.Add(new[] { "6", "-M1", "三相异步电动机", "Y2-90L-4 1.5kW", "1", "台", "通用", "AC380V 50Hz 4极" });
        rows.Add(new[] { "7", "-GS1", "开关电源", "LRS-120-24", "1", "只", "MEAN WELL 明纬", "AC220V / DC24V 5A" });
        rows.Add(new[] { "8", "-A1", "PLC CPU", "6ES7 214-1AG40-0XB0", "1", "台", "SIEMENS 西门子", "S7-1200 CPU 1214C DC/DC/DC 14DI/10DO" });
        rows.Add(new[] { "9", "-SB0", "急停按钮", "LAY37-02ZS", "1", "只", "正泰 CHINT", "2NC 旋转复位；1NC入安全链，1NC进I0.4" });
        rows.Add(new[] { "10", "-SB1", "按钮(绿)", "LAY37-10", "1", "只", "正泰 CHINT", "1NO 正转启动 I0.0" });
        rows.Add(new[] { "11", "-SB2", "按钮(黑)", "LAY37-10", "1", "只", "正泰 CHINT", "1NO 反转启动 I0.1" });
        rows.Add(new[] { "12", "-SB3", "按钮(红)", "LAY37-02", "1", "只", "正泰 CHINT", "2NC 停止；1NC入安全链，1NC进I0.2" });
        rows.Add(new[] { "13", "-HL1", "指示灯(绿)", "AD16-22D/G DC24V", "1", "只", "正泰 CHINT", "正转运行指示 Q0.2" });
        rows.Add(new[] { "14", "-HL2", "指示灯(黄)", "AD16-22D/Y DC24V", "1", "只", "正泰 CHINT", "反转运行指示 Q0.3" });
        rows.Add(new[] { "15", "-HL3", "指示灯(红)", "AD16-22D/R DC24V", "1", "只", "正泰 CHINT", "故障指示 Q0.4" });
        rows.Add(new[] { "16", "-X1", "端子排", "PT 10 (PXC.3211814)", "5", "片", "PHOENIX CONTACT", "总电源进线 L1/L2/L3/N/PE" });
        rows.Add(new[] { "17", "-X2", "端子排", "PT 10 (PXC.3211814)", "3", "片", "PHOENIX CONTACT", "电机出线 U/V/W" });
        rows.Add(new[] { "18", "-X2:PE", "接地端子", "PT 10-PE (PXC.3211822)", "1", "片", "PHOENIX CONTACT", "电机 PE 保护接地" });
        rows.Add(new[] { "19", "-X3", "端子排", "PT 10 (PXC.3211814)", "5", "片", "PHOENIX CONTACT", "PLC DI 输入转接 I0.0~I0.4" });
        rows.Add(new[] { "20", "-X4", "端子排", "PT 10 (PXC.3211814)", "5", "片", "PHOENIX CONTACT", "PLC DO 输出转接 Q0.0~Q0.4" });

        DrawTable(pg, 20, 258, colW, 9.5, headers, rows, 2.3, 2.0);
        DrawText(pg, "合计 20 项 / 39 件（不含备件）。部件号为工程内本地部件定义，量产前须替换为客户部件库中的正式订货号。", 20, 34, 2.05, Align.MiddleLeft);
        DrawText(pg, "选型依据: 三相异步电机 1.5kW 额定电流约 3.4A，接触器按 AC-3 9A 选型；热继电器整定 7.5~11A 覆盖额定电流。", 20, 28, 2.05, Align.MiddleLeft);
    }

    // ------------------------------------------------------------------ 页 6 端子排一览
    static void BuildPage6()
    {
        var pg = NewPage(6, DocumentTypeManager.DocumentType.TitlePage, "端子排一览表");
        DrawText(pg, "端子排一览表", 18, 276, 3.6, Align.MiddleLeft);
        DrawText(pg, "项目: MotorFwdRev_E2E  |  版本 R1  |  端子型号: PHOENIX CONTACT PT 10 / PT 10-PE", 18, 269, 2.1, Align.MiddleLeft);

        string[] headers = { "端子排", "端子号", "型号", "内侧连接(柜内)", "外侧连接(现场)", "电位/信号", "备注" };
        double[] colW = { 26, 24, 54, 90, 90, 60, 50 };
        var rows = new List<string[]>();
        rows.Add(new[] { "X1", "1", "PT 10", "QF1:1", "电源进线 L1", "L1 AC380V", "总电源" });
        rows.Add(new[] { "X1", "2", "PT 10", "QF1:3", "电源进线 L2", "L2 AC380V", "" });
        rows.Add(new[] { "X1", "3", "PT 10", "QF1:5", "电源进线 L3", "L3 AC380V", "" });
        rows.Add(new[] { "X1", "4", "PT 10", "QF1:7", "电源进线 N", "N AC220V", "" });
        rows.Add(new[] { "X1", "PE", "PT 10-PE", "PE 排", "保护接地", "PE", "黄绿" });
        rows.Add(new[] { "X2", "1", "PT 10", "FR:2/T1", "M1:U1", "U", "电机出线" });
        rows.Add(new[] { "X2", "2", "PT 10", "FR:4/T2", "M1:V1", "V", "" });
        rows.Add(new[] { "X2", "3", "PT 10", "FR:6/T3", "M1:W1", "W", "" });
        rows.Add(new[] { "X2", "PE", "PT 10-PE", "PE 排", "M1:PE", "PE", "黄绿" });
        rows.Add(new[] { "X3", "1", "PT 10", "A1:I0.0", "SB1:14", "I0.0 正转启动", "NO" });
        rows.Add(new[] { "X3", "2", "PT 10", "A1:I0.1", "SB2:14", "I0.1 反转启动", "NO" });
        rows.Add(new[] { "X3", "3", "PT 10", "A1:I0.2", "SB3:22", "I0.2 停止", "NC" });
        rows.Add(new[] { "X3", "4", "PT 10", "A1:I0.3", "FR:96", "I0.3 热过载", "NC" });
        rows.Add(new[] { "X3", "5", "PT 10", "A1:I0.4", "SB0:22", "I0.4 急停", "NC 安全相关" });
        rows.Add(new[] { "X4", "1", "PT 10", "A1:Q0.0", "KM1:A1(经互锁)", "Q0.0 KM1", "DC24V" });
        rows.Add(new[] { "X4", "2", "PT 10", "A1:Q0.1", "KM2:A1(经互锁)", "Q0.1 KM2", "DC24V" });
        rows.Add(new[] { "X4", "3", "PT 10", "A1:Q0.2", "HL1:X1", "Q0.2 正转指示", "DC24V" });
        rows.Add(new[] { "X4", "4", "PT 10", "A1:Q0.3", "HL2:X1", "Q0.3 反转指示", "DC24V" });
        rows.Add(new[] { "X4", "5", "PT 10", "A1:Q0.4", "HL3:X1", "Q0.4 故障指示", "DC24V" });

        DrawTable(pg, 20, 258, colW, 10.0, headers, rows, 2.3, 2.0);
        DrawText(pg, "共 4 个端子排 / 19 片端子（X1:5, X2:4, X3:5, X4:5）。", 20, 34, 2.05, Align.MiddleLeft);
        DrawText(pg, "注: 外侧连接栏为现场接线去向（按钮/指示灯/电机/电源），实际接线以现场核对为准；急停与互锁回路须人工评审。", 20, 28, 2.05, Align.MiddleLeft);
    }

    // ------------------------------------------------------------------ 输出
    static void DumpWires(string path)
    {
        var sb = new StringBuilder();
        sb.AppendLine("page\tstart\tstartpin\tend\tendpin");
        int count = 0;
        foreach (var pg in project.Pages)
        {
            foreach (var f in pg.Functions)
            {
                try
                {
                    foreach (var c in f.Connections)
                    {
                        string s = "", e = "";
                        string sd = "", ed = "";
                        try { var sp = c.StartPin; if (sp != null) { s = sp.ParentFunction != null ? sp.ParentFunction.Name : ""; sd = sp.Designation ?? ""; } } catch { }
                        try { var ep = c.EndPin; if (ep != null) { e = ep.ParentFunction != null ? ep.ParentFunction.Name : ""; ed = ep.Designation ?? ""; } } catch { }
                        sb.AppendLine(pg.Name + "\t" + s + "\t" + sd + "\t" + e + "\t" + ed);
                        count++;
                    }
                }
                catch { }
            }
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        L("WIRES=" + count);
    }

    public static void Run(string[] args)
    {
        string elkPath = Path.GetFullPath(args[0]);
        string qaDir = Path.GetFullPath(args[1]);
        logPath = Path.Combine(qaDir, "build.log");
        Directory.CreateDirectory(Path.GetDirectoryName(elkPath));
        Directory.CreateDirectory(qaDir);

        string templateZw9 = FindFile(new[] { @"C:\Users\Public\EPLAN\Data\模板", @"C:\Users\Public\EPLAN\Data\Templates" }, "IEC_bas001.zw9");

        string edbDir = Path.ChangeExtension(elkPath, ".edb");
        if (File.Exists(elkPath)) File.Delete(elkPath);
        if (Directory.Exists(edbDir)) Directory.Delete(edbDir, true);

        project = new ProjectManager().CreateProject(elkPath, templateZw9);
        try
        {
            foreach (var old in project.Pages.ToArray()) old.Remove();
            try
            {
                var ret = new Masterdata().AddToProjectEx(project, new StringCollection { frameName + ".fn1" });
                if (ret != null && ret.Count > 0) L("FRAME_IMPORT_WARN=" + string.Join(",", ret.Values.Cast<object>().Select(o => o.ToString()).ToArray()));
            }
            catch (Exception ex) { L("FRAME_IMPORT_FAIL=" + ex.Message); }

            iec = project.SymbolLibraries.Single(l => l.Name == "IEC_symbol");
            special = project.SymbolLibraries.Single(l => l.Name == "SPECIAL");
            try { L("CANHAVEART=" + project.CanHaveArticleData + " ARTICLES=" + project.Articles.Length); } catch (Exception ex) { L("ARTINFO_FAIL=" + ex.Message); }

            foreach (var l in project.LayerTable.Layers.Where(l => l.Id >= 100 && l.Id < 500 && l.Pen.ColorId == 5))
            {
                var pen = l.Pen; pen.ColorId = 0; l.Pen = pen; l.Store();
            }

            BuildPage1();
            L("PAGE1_OK");
            BuildPage2();
            L("PAGE2_OK");
            BuildPage3();
            L("PAGE3_OK");
            BuildPage4();
            L("PAGE4_OK");
            BuildPage5();
            BuildPage6();
            L("PAGES_DONE=" + project.Pages.Length);

            new Generate().Connections(project);
            try { new ConnectionService().PlaceConnectionDefinitionPoints(project, "", true); } catch (Exception ex) { L("CDP_FAIL=" + ex.Message); }
            new Generate().Connections(project);

            DumpWires(Path.Combine(qaDir, "wires.tsv"));

            new PrjMessagesCollection(project).Clear();
            new Check().VerifyProject(project, "Standard");

            int errs = 0, warns = 0, hints = 0;
            var tsv = new StringBuilder();
            tsv.AppendLine("category\tcode\tobject\tmessage");
            var it = new PrjMessagesCollection(project).GetPrjMsgEnumerator();
            while (it.MoveNext())
            {
                var pm = it.CurrentProjectMessage as ProjectMessage;
                string cat = pm == null ? "" : pm.GetCategory().ToString();
                if (cat == "Error") errs++;
                else if (cat == "Warning") warns++;
                else hints++;
                if (pm != null)
                {
                    string code = "", obj = "", msg = "";
                    try { code = pm.GetId().ToString(); } catch { }
                    try
                    {
                        var o1 = pm.GetObject1();
                        var f1 = o1 as Function;
                        if (f1 != null)
                        {
                            obj = f1.Name;
                            try { obj = obj + " @ " + f1.Page.Name; } catch { }
                        }
                        else
                        {
                            var ip = o1 as InterruptionPoint;
                            var pd = o1 as PotentialDefinition;
                            if (ip != null)
                            {
                                obj = "BP " + ip.VisibleName;
                                try { obj = obj + " @ " + ip.Page.Name; } catch { }
                            }
                            else if (pd != null)
                            {
                                obj = "PCP " + pd.PotentialName;
                                try { obj = obj + " @ " + pd.Page.Name; } catch { }
                            }
                            else if (o1 != null) { obj = o1.GetType().Name + " :: " + o1.ToString(); }
                        }
                    }
                    catch { }
                    try { msg = pm.GetText() ?? ""; } catch { }
                    tsv.AppendLine(cat + "\t" + code + "\t" + obj + "\t" + msg.Replace("\r", " ").Replace("\n", " "));
                }
            }
            File.WriteAllText(Path.Combine(qaDir, "eplan-check.tsv"), tsv.ToString(), new UTF8Encoding(false));
            L("CHECK Errors=" + errs + " Warnings=" + warns + " Others=" + hints);
            L("PAGES=" + project.Pages.Length);

            // 页清单
            var pl = new StringBuilder();
            foreach (var pg in project.Pages)
            {
                string nm = "";
                try { nm = pg.Name; } catch { }
                string ti = "";
                try { ti = pg.Properties.PAGE_NOMINATIOMN.ToString(); } catch { }
                pl.AppendLine(pg.Properties.PAGE_COUNTER.ToString() + "\t" + nm + "\t" + ti);
            }
            File.WriteAllText(Path.Combine(qaDir, "pages.tsv"), pl.ToString(), new UTF8Encoding(false));

            string draftPdf = Path.Combine(qaDir, "draft.pdf");
            new Export().PdfProject(project, "", draftPdf, Export.DegreeOfColor.Color, false, "zh_CN", false);
            L("DRAFT_PDF=" + draftPdf);
        }
        catch (Exception ex)
        {
            L("FATAL=" + ex.ToString());
            throw;
        }
        finally
        {
            try { project.Close(); } catch (Exception ex) { L("CLOSEFAIL=" + ex.Message); }
        }
    }
}
