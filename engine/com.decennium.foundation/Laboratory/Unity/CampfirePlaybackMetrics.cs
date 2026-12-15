#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System;
using System.Collections;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        // Optional development-player evidence. Record intervals between rendered
        // frames, not simulation ticks. Never poll a snapshot from the worker.
        private static readonly bool measureFrames=Array.IndexOf(Environment.GetCommandLineArgs(),"-campfireTiming")>=0;
        private static readonly bool captureFrames=Array.IndexOf(Environment.GetCommandLineArgs(),"-campfireCapture")>=0;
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
            }
            if(!captureFrames||Application.isEditor||Keyboard.current==null)return;
            var keys=Keyboard.current;
            if(keys.f9Key.wasPressedThisFrame||keys.f10Key.wasPressedThisFrame){
                string path=Path.Combine(Application.persistentDataPath,"DecenniumTestOnly","captures",DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ"));
                Directory.CreateDirectory(path);
                if(keys.f9Key.wasPressedThisFrame)ScreenCapture.CaptureScreenshot(Path.Combine(path,"screen.png"));
                else if(!recording)StartCoroutine(RecordClip(path));
            }
        }

        private void FlushFrames()
        {
            if(samples==0)return;
            Debug.Log($"CampfireFrames first={firstFrame} us="+string.Join(",",new ArraySegment<int>(intervalsUs,0,samples)));
            samples=0;
        }

        // A six-second opt-in clip for visual review, separate from benchmarks.
        // Keep the queue bounded and retain real capture times when frames drop.
        private IEnumerator RecordClip(string folder)
        {
            recording=true;
            double start=Time.realtimeSinceStartupAsDouble,next=start;
            var end=new WaitForEndOfFrame();
            while(Time.realtimeSinceStartupAsDouble-start<6){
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
