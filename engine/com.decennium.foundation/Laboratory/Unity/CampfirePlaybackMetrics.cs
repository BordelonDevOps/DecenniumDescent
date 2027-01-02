#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        // Optional development-player evidence. Record intervals between rendered
        // frames, not simulation ticks. Never poll a snapshot from the worker.
        private static readonly bool measureFrames=Array.IndexOf(Environment.GetCommandLineArgs(),"-campfireTiming")>=0;
        private readonly HashSet<long> clips=new HashSet<long>(),stills=new HashSet<long>();
        private long observed=-1;
        private double settled;
        private bool collect;
        private bool cameraStills;
        private int capturedViews,lastCameraInput=-1;
        private double cameraRest;

        private void ConfigurePlayback()
        {
            if(Application.isEditor||!measureFrames)return;
            cameraStills=Array.IndexOf(Environment.GetCommandLineArgs(),"-campfireCameraStills")>=0;
            foreach(var arg in Environment.GetCommandLineArgs()){
                var parts=arg.Split('=');
                if(parts.Length!=2)continue;
                var target=parts[0]=="-campfireClips"?clips:parts[0]=="-campfireStills"?stills:null;
                if(target==null)continue;
                foreach(var value in parts[1].Split(','))
                    if(long.TryParse(value,out var number)&&number>=0)target.Add(number);
            }
            collect=clips.Count+stills.Count>0;
        }
        private readonly int[] intervalsUs=new int[120];
        private int samples,firstFrame,outstanding;
        private double lastFrame;
        private bool recording;

        private void ObservePlayback()
        {
            if(measureFrames){
                double now=Time.realtimeSinceStartupAsDouble;
                if(lastFrame>0){
                    if(samples==0)firstFrame=Time.frameCount;
                    intervalsUs[samples++]=(int)Math.Round((now-lastFrame)*1000000);
                    if(samples==intervalsUs.Length)FlushFrames();
                }
                lastFrame=now;
                // Opt-in Windows player evidence, bounded and excluded from timing
                // comparisons. Capture only Unity's rendered scene after settling.
                if(cameraStills&&capturedViews<12&&view!=null&&cameraInputFrame>=0){
                    if(lastCameraInput!=cameraInputFrame){
                        lastCameraInput=cameraInputFrame;cameraRest=now;
                    }else if(cameraRest>0&&now-cameraRest>.75&&!CameraTravelling){
                        cameraRest=0;capturedViews++;
                        Debug.Log(FormattableString.Invariant($"CampfireCamera index={capturedViews} frame={Time.frameCount} revision={view.Revision} yaw={displayedYaw:F2} zoom={displayedZoom:F3} x={displayedFocus.x:F2} z={displayedFocus.z:F2} held={(CurrentCameraAim(out _)?1:0)} follow={(view.FollowAction?1:0)}"));
                        ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDirectory(view.Revision),"view-"+capturedViews+".png"));
                    }
                }
            }
            if(!collect||view==null||view.Revision<0)return;
            long revision=view.Revision;
            if(revision!=observed){
                observed=revision;
                settled=lastFrame;
                if(!recording&&clips.Remove(revision))StartCoroutine(RecordClip(CaptureDirectory(revision)));
            }
            if(lastFrame-settled>1.35&&stills.Remove(revision))
                ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDirectory(revision),"screen.png"));
        }

        private static string CaptureDirectory(long revision)
        {
            string path=Path.Combine(Application.persistentDataPath,"DecenniumTestOnly","captures",
                DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")+"-r"+revision);
            return Directory.CreateDirectory(path).FullName;
        }

        private void FlushFrames()
        {
            if(samples==0)return;
            Debug.Log($"CampfireFrames first={firstFrame} us="+string.Join(",",new ArraySegment<int>(intervalsUs,0,samples)));
            samples=0;
        }

        // A four-second opt-in clip for visual review, separate from benchmarks.
        // Keep the queue bounded and retain real capture times when frames drop.
        private IEnumerator RecordClip(string folder)
        {
            recording=true;
            double start=Time.realtimeSinceStartupAsDouble,next=start;
            var end=new WaitForEndOfFrame();
            while(Time.realtimeSinceStartupAsDouble-start<4){
                yield return end;
                double now=Time.realtimeSinceStartupAsDouble;
                if(now<next||Volatile.Read(ref outstanding)>=4)continue;
                next=Math.Max(next+1d/24,now);
                int width=Screen.width,height=Screen.height;
                var texture=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(texture);
                var file=Path.Combine(folder,((int)((now-start)*1000)).ToString("D5")+".jpg");
                Interlocked.Increment(ref outstanding);
                AsyncGPUReadback.Request(texture,0,TextureFormat.RGBA32,read=>{
                    RenderTexture.ReleaseTemporary(texture);
                    if(read.hasError){Interlocked.Decrement(ref outstanding);return;}
                    byte[] pixels=read.GetData<byte>().ToArray();
                    Task.Run(()=>{
                        try{
                            var jpg=ImageConversion.EncodeArrayToJPG(pixels,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
                                (uint)width,(uint)height,0,92);
                            File.WriteAllBytes(file,jpg);
                        }catch(Exception ex){Debug.LogException(ex);}
                        finally{Interlocked.Decrement(ref outstanding);}
                    });
                });
            }
            recording=false;
        }
    }
}
#endif
