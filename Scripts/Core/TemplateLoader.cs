using UnityEngine;

/// <summary>
/// Populates a ChipProject with starter components for each template.
/// Pure C# — no Python dependency.
/// </summary>
public static class TemplateLoader
{
    public static void LoadTemplate(ChipProject p, ComponentRegistry reg)
    {
        switch (p.template)
        {
            case ChipTemplate.CPU:    LoadCPU(p);    break;
            case ChipTemplate.Memory: LoadMemory(p); break;
            case ChipTemplate.GPU:    LoadGPU(p);    break;
            case ChipTemplate.IoT:    LoadIoT(p);    break;
            case ChipTemplate.Neural: LoadNeural(p); break;
            case ChipTemplate.Custom: LoadASIC(p);   break;
        }
    }

    // ── RISC-V / CPU ──────────────────────────────────────────────────
    static void LoadCPU(ChipProject p)
    {
        string[] coreIds = new string[4];
        Vector3[] pos = { new(2,0,2), new(4,0,2), new(2,0,4), new(4,0,4) };
        for (int i=0;i<4;i++) { var d=p.AddComponent("cpu_core",pos[i],Quaternion.identity); d.label=$"Core_{i}"; coreIds[i]=d.instanceId; }

        var cache = p.AddComponent("cache_l2", new(3,0,6), Quaternion.identity); cache.label="L2_Cache";
        foreach (var id in coreIds) p.AddConnection(id,"out_0",cache.instanceId,"in_0");

        var memCtrl = p.AddComponent("memory_controller", new(3,0,8), Quaternion.identity); memCtrl.label="MemCtrl";
        p.AddConnection(cache.instanceId,"out_0",memCtrl.instanceId,"in_0");

        var clk = p.AddComponent("clock_gen", new(7,0,5), Quaternion.identity); clk.label="PLL";
        foreach (var id in coreIds) p.AddConnection(clk.instanceId,"clk","id","clk_in");

        p.boardSize = new(12,12);
    }

    // ── Memory Controller (DDR5) ──────────────────────────────────────
    static void LoadMemory(ChipProject p)
    {
        string[] bankIds = new string[8];
        for (int i=0;i<8;i++) { float x=1+(i%4)*2f, z=1+(i/4)*3f; var b=p.AddComponent("dram_bank",new(x,0,z),Quaternion.identity); b.label=$"Bank_{i}"; bankIds[i]=b.instanceId; }
        var rad=p.AddComponent("row_decoder",new(0,0,3),Quaternion.identity); rad.label="RowDecoder";
        var cad=p.AddComponent("col_decoder",new(5,0,7),Quaternion.identity); cad.label="ColDecoder";
        foreach (var id in bankIds) { p.AddConnection(rad.instanceId,"addr",id,"row"); p.AddConnection(cad.instanceId,"addr",id,"col"); }
        p.boardSize=new(10,10);
    }

    // ── GPU Pipeline ──────────────────────────────────────────────────
    static void LoadGPU(ChipProject p)
    {
        string[] sIds=new string[6];
        for (int i=0;i<6;i++) { var s=p.AddComponent("shader_core",new(1+i*1.5f,0,2),Quaternion.identity); s.label=$"SM_{i}"; sIds[i]=s.instanceId; }
        var raster=p.AddComponent("raster_unit",new(4,0,5),Quaternion.identity); raster.label="Rasterizer";
        var rop=p.AddComponent("rop_unit",new(4,0,7),Quaternion.identity); rop.label="ROP";
        var vram=p.AddComponent("vram",new(4,0,9),Quaternion.identity); vram.label="VRAM";
        foreach (var id in sIds) p.AddConnection(id,"out",raster.instanceId,"in");
        p.AddConnection(raster.instanceId,"out",rop.instanceId,"in");
        p.AddConnection(rop.instanceId,"out",vram.instanceId,"in");
        p.boardSize=new(12,12);
    }

    // ── IoT SoC ───────────────────────────────────────────────────────
    static void LoadIoT(ChipProject p)
    {
        var adc=p.AddComponent("adc_unit",new(1,0,1),Quaternion.identity); adc.label="ADC";
        var mcu=p.AddComponent("mcu_core",new(4,0,3),Quaternion.identity); mcu.label="MCU";
        var rf =p.AddComponent("rf_transceiver",new(7,0,1),Quaternion.identity); rf.label="RF";
        var pmu=p.AddComponent("power_manager",new(4,0,6),Quaternion.identity); pmu.label="PMU";
        p.AddConnection(adc.instanceId,"out",mcu.instanceId,"in");
        p.AddConnection(mcu.instanceId,"out",rf.instanceId,"in");
        p.AddConnection(pmu.instanceId,"pwr",mcu.instanceId,"vdd");
        p.AddConnection(pmu.instanceId,"pwr",rf.instanceId,"vdd");
        p.boardSize=new(10,8);
    }

    // ── Neural Inference (Systolic Array) ─────────────────────────────
    static void LoadNeural(ChipProject p)
    {
        string[,] ids=new string[4,4];
        for (int r=0;r<4;r++) for (int c=0;c<4;c++) { var m=p.AddComponent("mac_unit",new(1+c*2f,0,1+r*2f),Quaternion.identity); m.label=$"MAC[{r},{c}]"; ids[r,c]=m.instanceId; }
        for (int r=0;r<4;r++) for (int c=0;c<3;c++) p.AddConnection(ids[r,c],"h_out",ids[r,c+1],"h_in");
        for (int c=0;c<4;c++) for (int r=0;r<3;r++) p.AddConnection(ids[r,c],"v_out",ids[r+1,c],"v_in");
        var acc=p.AddComponent("accumulator",new(4,0,9),Quaternion.identity); acc.label="Accumulator";
        for (int c=0;c<4;c++) p.AddConnection(ids[3,c],"out",acc.instanceId,"in");
        p.boardSize=new(12,12);
    }

    // ── Custom ASIC ───────────────────────────────────────────────────
    static void LoadASIC(ChipProject p)
    {
        var enc =p.AddComponent("encrypt_core",new(2,0,2),Quaternion.identity); enc.label="AES_Engine";
        var dsp =p.AddComponent("dsp_unit",new(5,0,2),Quaternion.identity); dsp.label="DSP";
        var io  =p.AddComponent("io_controller",new(2,0,5),Quaternion.identity); io.label="IO_Ctrl";
        var mem =p.AddComponent("sram",new(5,0,5),Quaternion.identity); mem.label="SRAM";
        p.AddConnection(enc.instanceId,"out",dsp.instanceId,"in");
        p.AddConnection(io.instanceId,"out",enc.instanceId,"in");
        p.AddConnection(dsp.instanceId,"mem",mem.instanceId,"addr");
        p.boardSize=new(10,10);
    }
}
