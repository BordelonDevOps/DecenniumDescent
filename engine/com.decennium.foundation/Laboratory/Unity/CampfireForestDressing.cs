#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD)
using System.Collections.Generic;
using UnityEngine;

namespace Decennium.Foundation.Laboratory
{
    public sealed partial class CampfireTacticalWorld
    {
        // Cosmetic geometry only. All samples use a separate local seed.
        // One material per batch, with bounds local to the stand of plants.
        private sealed class ForestBatch
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int> indices = new List<int>();
            private readonly Material surface;
            public ForestBatch(Material surface) { this.surface = surface; }

            public void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                indices.Add(n); indices.Add(n+1); indices.Add(n+2);
            }
            public void Sheet(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Face(a,b,c); Face(a,c,d);
                Face(c,b,a); Face(d,c,a);
            }
            // Sweep a cross-section around local Y. Returning down the inside
            // gives hollow cookware a distinct lip, even from directly above.
            public void Turn(Vector3 origin,Quaternion frame,params (float radius,float height)[] profile)
            {
                const int steps=14;
                var up=frame*Vector3.up;
                var left=frame*Vector3.right;
                for(int i=1;i<=steps;i++){
                    var right=frame*Radial((i%steps)*(2*Mathf.PI/steps));
                    var a=origin+up*profile[0].height+left*profile[0].radius;
                    var b=origin+up*profile[0].height+right*profile[0].radius;
                    for(int j=1;j<profile.Length;j++){
                        var center=origin+up*profile[j].height;
                        var c=center+left*profile[j].radius;
                        var d=center+right*profile[j].radius;
                        if(profile[j].radius>0)Face(a,c,d);
                        if(profile[j-1].radius>0)Face(a,d,b);
                        a=c;b=d;
                    }
                    left=right;
                }
            }
            public void Pole(Vector3 a, Vector3 b, float width, float tipWidth)
            {
                Vector3 dir = (b-a).normalized;
                Vector3 right = Vector3.Cross(dir, Mathf.Abs(dir.y)>.95f ? Vector3.right : Vector3.up).normalized;
                Vector3 forward = Vector3.Cross(dir,right);
                Vector3 Offset(int i)
                {
                    float angle = i*(Mathf.PI/3);
                    return right*Mathf.Cos(angle) + forward*Mathf.Sin(angle);
                }
                for(int i=0;i<6;i++){
                    Vector3 edge = Offset(i), next = Offset(i+1);
                    var p = a+edge*width; var q = a+next*width;
                    var r = b+next*tipWidth; var s = b+edge*tipWidth;
                    Face(p,q,r); Face(p,r,s); Face(s,r,b); Face(q,p,a);
                }
            }
            public void Finish(CampfireTacticalWorld owner, string name, bool castShadows = false)
            {
                if(vertices.Count==0)return;
                var mesh = new Mesh { name = name };
                if(vertices.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                if(surface.mainTexture!=null){
                    var uv=new Vector2[vertices.Count];
                    for(int i=0;i<vertices.Count;i++){
                        var v=vertices[i];
                        uv[i]=new Vector2(v.x*.76f+v.z*.43f,v.y*.88f+v.z*.52f);
                    }
                    mesh.uv=uv;
                }
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                owner.meshes.Add(mesh);
                var go = new GameObject(name);
                go.transform.SetParent(owner.environmentRoot,false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = surface;
                if(!castShadows)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static float Range(System.Random rng,float min,float max)
            => min+(float)rng.NextDouble()*(max-min);

        private static Vector3 Radial(float angle)
            => new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));

        private static float HearthIntensity()
        {
            float t=Time.unscaledTime;
            return 26.4f + 1.14f*Mathf.Sin(t*8.4f)+.64f*Mathf.Sin(t*12.3f)+.38f*Mathf.Sin(t*23.2f);
        }

        private void DressForestEdge(Material wood, Material needles, Material tips, Material moss, Material slate,
            ForestShade shade, Material cloth, Material rust,Vector3 hearth)
        {
            var rng = new System.Random(1331407);
            var bark = new ForestBatch(wood);
            // A single canopy mesh wrapped around the map can never leave the
            // camera frustum. Split each side in half, keeping every tree intact
            // and letting Unity cull the camera and shadow passes independently.
            const int stands=4*2;
            var dark=new ForestBatch[stands];
            var pine=new ForestBatch[stands];
            for(int i=0;i<stands;i++){
                dark[i]=new ForestBatch(needles);
                pine[i]=new ForestBatch(tips);
            }
            var grass = new ForestBatch(moss);
            var fern = new ForestBatch(Material("Blue fern",new Color(.094f,.204f,.151f)));
            var straw = new ForestBatch(Material("Dry seed heads",new Color(.36f,.27f,.143f)));
            var leaves = new ForestBatch(Material("Burnished fallen leaves",new Color(.395f,.213f,.081f)));
            var edge = new ForestBatch(Material("Sage grass tips",new Color(.247f,.324f,.156f)));
            var flint = new ForestBatch(slate);

            // The tall silhouettes stay outside all traversable cells. Lower trees
            // on the near lip preserve a clear view onto the staging area.
            for(int i=0;i<166;i++){
                float x, y;
                int side=i%4;
                if(side<2){
                    x=side==0 ? -Range(rng,1.28f,5.55f) : 14+Range(rng,1.28f,5.55f);
                    y=Range(rng,-3f,17f);
                }else{
                    x=Range(rng,-3f,17f);
                    y=side==2 ? 12+Range(rng,1.28f,5.55f) : -Range(rng,1.55f,5.9f);
                }
                float margin=Mathf.Max(Mathf.Max(-x,x-14),Mathf.Max(-y,y-12));
                float h=Mathf.Min((margin-.51f)*1.72f,Range(rng,3.65f,8.4f));
                var tree=new Vector3((x-2)*Cell,-.04f,(y-2)*Cell);
                int stand=side*2+((side<2?y:x)<7f?0:1);
                ForestFir(tree,h,rng,bark,dark[stand],pine[stand]);
            }
            // Scatter plant islands along the same noise field used to paint
            // the footpaths. Keep prostrate leaves on bare earth and all over
            // the turf. Nothing here participates in picking or pathfinding.
            for(int i=0;i<3600;i++){
                float x=Range(rng,-2.7f,16.7f),y=Range(rng,-2.7f,14.7f);
                float broad=Mathf.PerlinNoise(x*.55f+73,y*.55f+29);
                float fine=Mathf.PerlinNoise(x*6.5f+17,y*6.5f+61);
                float wear=ClearingWear(x,y,broad,fine);
                float patch=Mathf.PerlinNoise(x*1.78f+57,y*1.78f+8);
                var p=new Vector3((x-2)*Cell,-.024f,(y-2)*Cell);
                bool outside=x<-.65f||x>14.65f||y<-.65f||y>12.65f;
                float spin=Range(rng,0,6.28f);
                if(wear<.60f&&patch>.47f&&rng.Next(8)==0){
                    for(int j=0;j<3;j++){
                        var mid=p+Radial(spin+j*2.39f)*Range(rng,.06f,.47f);
                        var axis=Radial(spin+j*.83f)*Range(rng,.051f,.139f);
                        var cross=Vector3.Cross(axis,Vector3.up)*.48f;
                        var tip=mid+axis+Vector3.up*.025f;
                        var leaf=j==0 ? straw : leaves;
                        leaf.Face(mid-axis,mid+cross,tip);
                        leaf.Face(mid-axis,tip,mid-cross);
                    }
                }
                if(wear>.34f&&wear<.73f&&i%9==0){
                    var axis=Radial(spin)*Range(rng,.052f,.129f);
                    var offset=Vector3.Cross(axis,Vector3.up)*.58f;
                    var ridge=p+Vector3.up*Range(rng,.020f,.061f);
                    flint.Face(p+axis,ridge,p+offset);flint.Face(p+offset,ridge,p-axis);
                    flint.Face(p-axis,ridge,p-offset);flint.Face(p-offset,ridge,p+axis);
                }
                if(wear>.83f||patch<.23f+wear*.60f)continue;
                float height=outside ? Range(rng,.26f,.81f) : Range(rng,.105f,.355f)*(1-.6f*wear);
                // Shorten plants around each actor anchor. This samples the
                // fixed lattice only and never depends on an actual occupant.
                if(!outside&&new Vector2(x-Mathf.Round(x),y-Mathf.Round(y)).sqrMagnitude<.093f)height*=.43f;
                if(!outside&&height>.15f)shade.Stamp(p,height*1.65f,height*1.42f,0,.14f,69);
                if(patch>.56f&&i%3==0)ForestFronds(p,spin,height,rng,fern,edge);
                else{
                    var clump=patch>.58f ? grass : fern;
                    for(int j=0;j<6;j++){
                        var dir=Radial(spin+j*2.39f);
                        var root=p+dir*Range(rng,.03f,.15f);
                        var across=Vector3.Cross(dir,Vector3.up)*Range(rng,.014f,.034f);
                        var tip=root+(Vector3.up*Range(rng,.58f,1.04f)+dir*Range(rng,.22f,.81f))*height;
                        var blade=j==0 ? (i%13==0 ? straw : edge) : clump;
                        blade.Face(root-across,tip,root+across);
                        blade.Face(root+across,tip,root-across);
                    }
                }
            }
            // Drape clusters of fern and bramble against the feet of the two
            // outcrops to soften the straight native collision boundary. Keep
            // the approaches at the tips of both spurs clear for silhouettes.
            for(int i=0;i<97;i++){
                bool spur=i%3==0;
                float side=i%2==0?1:-1;
                float offset=Range(rng,.35f,.55f)*side;
                float along=spur?Range(rng,6.15f,8.09f):Range(rng,2.00f,7.65f);
                var at=spur?new Vector3(2+offset,0,along-2)*Cell:new Vector3(along-2,0,2+offset)*Cell;
                float scale=.28f+.145f*Mathf.Sin(along*2.42f+side*2.1f)+.095f*Mathf.Sin(along*5.29f);
                if(scale>.12f)shade.Stamp(at,scale*1.7f,scale*1.35f,0,.23f,85);
                if(scale>.12f)ForestFronds(at-Vector3.up*.028f,along,scale,rng,fern,grass);
            }
            DressRockSkirts(bark,flint,straw,leaves);
            DressFootpaths(bark,leaves,straw,edge,flint,shade);
            CampSeatLog(Position(7,7)+new Vector3(-.62f,0,.65f),-34,bark,straw,leaves,shade);
            CampSeatLog(Position(9,8)+new Vector3(.67f,0,-.64f),28,bark,straw,leaves,shade);
            CampSeatLog(Position(8,9)+new Vector3(.67f,0,.64f),84,bark,straw,leaves,shade);
            var canvas = new ForestBatch(cloth);
            var seam = new ForestBatch(rust);
            var dyed=Material("River blue wool",new Color(.218f,.425f,.453f));
            dyed.mainTexture=cloth.mainTexture;
            var blue=new ForestBatch(dyed);
            var shadow = new ForestBatch(Material("Inside the canvas",new Color(.056f,.034f,.032f)));
            var thread = new ForestBatch(Material("Twisted guy ropes",new Color(.74f,.60f,.41f)));
            // Share draws with the shelters. The bedding and mess kit remain
            // low, cosmetic and traversable, with no primitive colliders.
            CampBedroll(Position(10,8)+new Vector3(.78f,0,.87f),-38,canvas,seam,thread,shade);
            CampBedroll(Position(9,10)+new Vector3(.75f,0,-.77f),19,blue,canvas,thread,shade);
            CampBedroll(Position(6,9)+new Vector3(.80f,0,.74f),-67,canvas,blue,thread,shade);
            CampBedroll(Position(5,9)+new Vector3(.86f,0,.91f),-34,seam,canvas,thread,shade);
            CampBedroll(Position(10,10)+new Vector3(.81f,0,-.65f),37,canvas,seam,thread,shade);
            CampBedroll(Position(11,8)+new Vector3(.78f,0,.83f),-24,seam,blue,thread,shade);
            CampProvisions(hearth,bark,canvas,seam,blue,thread,shade);
            foreach(int x in new[]{6,9}){
                if(!CampfireApproachProfile.Opaque(x,11)||!CampfireApproachProfile.Opaque(x+1,11))continue;
                var center=(Position(x,11)+Position(x+1,11))*.5f;
                PitchCanvas(center,x==6?1:-1,bark,x==6?canvas:blue,x==6?seam:canvas,thread,shadow);
                shade.Cast(center,4.14f,2.38f,x==6?1.84f:1.62f);
                shade.Cast(center+Vector3.back*.69f,3.87f,1.04f,.64f);
            }
            bark.Finish(this,"Pine and shelter timbers",true);
            for(int i=0;i<stands;i++){
                dark[i].Finish(this,"Pine boughs "+i,true);
                pine[i].Finish(this,"Silver branch tips "+i,true);
            }
            grass.Finish(this,"Clearings and tussocks");
            fern.Finish(this,"Fern beds");
            edge.Finish(this,"Sage grass");
            straw.Finish(this,"Dry grass");
            leaves.Finish(this,"Fallen leaves");
            flint.Finish(this,"Gravel in the tracks");
            canvas.Finish(this,"Waxed shelter canvas",true);
            seam.Finish(this,"Dyed canvas hems",true);
            blue.Finish(this,"River blue shelter and bedding",true);
            shadow.Finish(this,"Recessed shelter entrances");
            thread.Finish(this,"Shelter lashings");
        }

        // Split trunks tucked between the sleeping mats. These share the
        // existing timber and litter draws and sit below the actors' shins.
        private static void CampSeatLog(Vector3 p,float turn,ForestBatch bark,ForestBatch heartwood,
            ForestBatch sapwood,ForestShade shade)
        {
            var rotation=Quaternion.Euler(0,turn,0);
            var axis=rotation*Vector3.right;
            var across=rotation*Vector3.forward;
            var center=p+Vector3.up*.128f;
            var a=center-axis*.59f+across*.025f;
            var b=center+axis*.57f-Vector3.up*.016f;
            shade.Cast(p,1.32f,.45f,.31f,turn);
            // Continuous taper with a gentle bend and chipped ends. All
            // bark facets meet edge to edge, including the two cut faces.
            const int sides=14;
            var ringA=new Vector3[sides];var ringB=new Vector3[sides];
            var middle=new Vector3[sides];
            for(int i=0;i<sides;i++){
                float angle=i*(Mathf.PI*2/sides)+.14f;
                var radial=(Vector3.up*Mathf.Cos(angle)+across*Mathf.Sin(angle))*(1+.041f*Mathf.Sin(i*2.36f+turn));
                float chip=.018f*Mathf.Cos(i*2.31f+turn);
                ringA[i]=a+radial*.189f+axis*chip;
                ringB[i]=b+radial*.151f-axis*chip;
                middle[i]=center+radial*(.166f+chip*.64f)-across*.018f+axis*chip*4;
            }
            for(int i=0;i<sides;i++){
                int j=(i+1)%sides;
                bark.Face(ringA[i],ringA[j],middle[j]);
                bark.Face(ringA[i],middle[j],middle[i]);
                bark.Face(middle[i],middle[j],ringB[j]);
                bark.Face(middle[i],ringB[j],ringB[i]);
                // Concentric sapwood outlines reveal the direction of the cut.
                Cap(a,ringA[j],ringA[i]);
                Cap(b,ringB[i],ringB[j]);
            }
            void Cap(Vector3 cut,Vector3 left,Vector3 right)
            {
                var innerLeft=Vector3.Lerp(cut,left,.79f);
                var innerRight=Vector3.Lerp(cut,right,.79f);
                sapwood.Face(left,right,innerRight);sapwood.Face(left,innerRight,innerLeft);
                heartwood.Face(innerLeft,innerRight,cut);
            }
            var basePoint=center+axis*.26f;
            var tip=basePoint+Vector3.up*.184f+across*.136f+axis*.084f;
            bark.Pole(basePoint,tip,.089f,.062f);
            heartwood.Pole(tip,tip+Vector3.up*.014f,.056f,.041f);
        }

        // Windrows vary in density across the verge. Exposed footpaths collect
        // pale flakes and a few broken twigs, with taller seed stems on the turf.
        private static void DressFootpaths(ForestBatch bark,ForestBatch copper,ForestBatch straw,
            ForestBatch grass,ForestBatch chips,ForestShade shade)
        {
            var rng=new System.Random(781624);
            for(int i=0;i<900;i++){
                float x=Range(rng,-.35f,14.35f),y=Range(rng,-.35f,12.35f);
                float broad=Mathf.PerlinNoise(x*.55f+73,y*.55f+29);
                float fine=Mathf.PerlinNoise(x*6.5f+17,y*6.5f+61);
                float wear=ClearingWear(x,y,broad,fine);
                if(wear<.06f||wear>.96f||new Vector2(x-8,y-8).sqrMagnitude<1.4f)continue;
                bool verge=wear<.47f;
                var p=new Vector3((x-2)*Cell,-.021f,(y-2)*Cell);
                float angle=Range(rng,0,Mathf.PI*2);
                var along=Radial(angle);
                var across=Vector3.Cross(along,Vector3.up);
                if(verge&&broad>.47f&&i%3==0){
                    for(int j=0;j<5;j++){
                        var root=p+Radial(angle+j*2.4f)*Range(rng,.024f,.24f);
                        var tip=root+Vector3.up*Range(rng,.12f,.31f)+along*Range(rng,.04f,.16f);
                        var wedge=Radial(angle+j*2.9f)*.018f;
                        grass.Sheet(root-wedge,root+wedge,tip+wedge*.26f,tip-wedge*.26f);
                        straw.Sheet(tip-wedge,tip+wedge,tip+Vector3.up*.065f+wedge*.3f,tip+Vector3.up*.065f-wedge*.3f);
                    }
                    shade.Stamp(p,.43f,.29f,0,.15f,54);
                }else if(i%9==0){
                    var elbow=p+Vector3.up*.021f;
                    bark.Pole(p-along*.21f,elbow,.018f,.024f);
                    bark.Pole(elbow,p+along*.21f+across*.074f,.022f,.009f);
                }
                for(int j=0;j<(verge?8:4);j++){
                    var mid=p+along*Range(rng,-.38f,.38f)+across*Range(rng,-.16f,.16f);
                    var axis=Radial(angle+j*1.476f)*Range(rng,.035f,verge?.115f:.087f);
                    var side=Vector3.Cross(axis,Vector3.up)*Range(rng,.39f,.72f);
                    var spine=mid+Vector3.up*Range(rng,.014f,.037f)+axis*.23f;
                    var layer=verge?(j%4==0?straw:copper):chips;
                    layer.Face(mid-axis,mid+side,spine);layer.Face(mid+side,mid+axis,spine);
                    layer.Face(mid+axis,mid-side,spine);layer.Face(mid-side,mid-axis,spine);
                    shade.Stamp(mid,.13f,.10f,0,.064f,70);
                }
            }
        }

        // Fallen twigs, shale flakes and windrows of dry leaves collect along
        // the rock feet. Keep this layer prostrate, in the existing batches.
        private static void DressRockSkirts(ForestBatch bark,ForestBatch flint,ForestBatch straw,ForestBatch leaves)
        {
            var rng=new System.Random(97421);
            for(int i=0;i<48;i++){
                bool spur=i%3==0;
                float side=i%2==0?1:-1;
                float along=spur?Range(rng,6,8):Range(rng,2,8);
                float drift=side*Range(rng,.42f,.63f);
                var basePoint=spur?new Vector3(2+drift,0,along-2):new Vector3(along-2,0,2+drift);
                var point=basePoint*Cell-Vector3.up*.021f;
                var tangent=spur?Vector3.forward:Vector3.right;
                var lateral=Vector3.Cross(tangent,Vector3.up);
                if(i%4==0){
                    var knot=point+Vector3.up*.028f;
                    bark.Pole(point-tangent*.45f,knot,.02f,.043f);
                    bark.Pole(knot,point+tangent*.32f+lateral*.18f,.043f,.016f);
                    bark.Pole(knot,point+tangent*.18f-lateral*.16f,.026f,.011f);
                }
                for(int j=0;j<11;j++){
                    var mid=point+tangent*Range(rng,-.7f,.7f)+lateral*Range(rng,-.24f,.24f);
                    var axis=Radial(Range(rng,0,6.28f))*Range(rng,.054f,.163f);
                    var across=Vector3.Cross(axis,Vector3.up)*Range(rng,.31f,.68f);
                    var ridge=mid+Vector3.up*(j<4?.081f:.031f)+axis*.28f;
                    var surface=j<4?flint:j==5?straw:leaves;
                    surface.Face(mid+axis,ridge,mid+across);
                    surface.Face(mid+across,ridge,mid-axis);
                    surface.Face(mid-axis,ridge,mid-across);
                    surface.Face(mid-across,ridge,mid+axis);
                }
            }
        }

        private static void ForestFir(Vector3 p,float height,System.Random rng,ForestBatch bark,ForestBatch dark,ForestBatch tips)
        {
            Vector3 lean=Radial(Range(rng,0,6.28f))*.056f;
            Vector3 axis=(Vector3.up+lean)*height;
            bark.Pole(p,p+axis,height*.045f,.016f);
            float width=Range(rng,.246f,.335f);
            for(int tier=0;tier<7;tier++){
                var level=.21f+.117f*tier;
                var center=p+axis*level;
                float span=height*width*(1.04f-tier*.132f);
                for(int j=0;j<9;j++){
                    var dir=Radial(j*.698f+tier*.89f+Range(rng,-.10f,.10f));
                    var flank=Vector3.Cross(dir,Vector3.up)*span*.36f;
                    var tip=center+dir*(span*Range(rng,.72f,1.20f))-Vector3.up*span*Range(rng,.15f,.48f);
                    var ridge=center+axis*.14f;
                    var side=center+dir*span*.47f-Vector3.up*span*.18f;
                    var surface=(j+tier)%6==0?tips:dark;
                    surface.Face(ridge,side+flank,tip);surface.Face(ridge,tip,side-flank);
                    surface.Face(center,tip,side+flank);surface.Face(center,side-flank,tip);
                }
            }
        }

        private static void ForestFronds(Vector3 p,float spin,float height,System.Random rng,ForestBatch fern,ForestBatch edge)
        {
            for(int i=0;i<7;i++){
                var dir=Radial(spin+i*2.4f);
                var cross=Vector3.Cross(dir,Vector3.up);
                float size=Range(rng,.72f,1.30f)*height;
                var end=p+(dir*1.33f+Vector3.up*.63f)*size;
                var crest=p+(dir*.54f+Vector3.up)*size;
                var body=cross*(size*.122f);
                var leaf=i%3==0?edge:fern;
                leaf.Face(p,crest+body,crest);leaf.Face(p,crest,crest-body);
                leaf.Face(crest,crest+body,end);leaf.Face(crest,end,crest-body);
                if(size<.215f)continue;
                for(int j=0;j<5;j++){
                    float t=(j+1)/6f;
                    var joint=t<.5f?Vector3.Lerp(p,crest,t*2):Vector3.Lerp(crest,end,t*2-1);
                    var tip=joint+(dir*.31f+Vector3.up*(.16f-t*.21f))*size;
                    var flank=body*(2.25f-t);
                    var blade=j==4?edge:leaf;
                    blade.Face(joint,tip+flank,tip-flank*.12f);
                    blade.Face(joint,tip+flank*.12f,tip-flank);
                }
            }
        }

        // A small roll with cinched straps and recessed ends. Its axis runs
        // along local X so the same profile fits bedding and the packed kit.
        private static void BoundRoll(Vector3 center,float turn,ForestBatch wool,ForestBatch straps)
        {
            var frame=Quaternion.Euler(0,turn,-90);
            wool.Turn(center,frame,(0,-.356f),(.09f,-.37f),(.135f,-.367f),(.143f,-.314f),
                (.124f,-.21f),(.146f,.01f),(.124f,.21f),(.14f,.32f),(.123f,.37f),(.08f,.37f),(0,.351f));
            for(int s=-1;s<=1;s+=2){
                var tie=center+frame*Vector3.up*(s*.21f);
                straps.Turn(tie,frame,(.119f,-.029f),(.135f,-.026f),(.135f,.026f),(.119f,.029f));
                var knot=tie+frame*Vector3.left*.134f;
                straps.Pole(knot,knot+frame*new Vector3(.04f,.041f,-.104f),.018f,.012f);
            }
        }

        private static void CampBedroll(Vector3 p,float angle,ForestBatch quilt,ForestBatch seam,
            ForestBatch straps,ForestShade shade)
        {
            var frame=Quaternion.Euler(0,angle,0);
            shade.Cast(p,.93f,1.67f,.10f,angle);
            Vector3 Stitch(int x,int z)
            {
                float u=x/8f,v=z/16f;
                float wave=angle*.35f+v*13+u*4;
                float loft=x==0||x==8||z==0||z==16?-.039f:
                    .036f+.022f*Mathf.Sin(wave)+.012f*Mathf.Sin(wave*2.73f);
                return p+frame*new Vector3((u-.5f)*.90f+.026f*Mathf.Cos(wave),
                    loft,(v-.5f)*1.64f+.02f*Mathf.Sin(wave));
            }
            for(int z=0;z<16;z++)for(int x=0;x<8;x++){
                var a=Stitch(x,z);var b=Stitch(x,z+1);var c=Stitch(x+1,z+1);var d=Stitch(x+1,z);
                var layer=z==3||z==11||x==0||x==7?seam:quilt;
                layer.Face(a,b,c);layer.Face(a,c,d);
            }
            seam.Turn(p+frame*new Vector3(.035f,.096f,-.54f),frame*Quaternion.Euler(0,-7,-90),
                (0,-.28f),(.088f,-.23f),(.108f,-.115f),(.089f,0),(.12f,.153f),(.083f,.222f),(0,.28f));
            BoundRoll(p+frame*new Vector3(.023f,.154f,.55f),angle+4,seam,straps);
        }

        private static void CampProvisions(Vector3 hearth,ForestBatch wood,ForestBatch linen,
            ForestBatch rust,ForestBatch blue,ForestBatch rope,ForestShade shade)
        {
            var supplies=Position(11,9)+new Vector3(1.04f,0,.94f);
            shade.Cast(supplies,1.49f,1.09f,.4f);
            for(int i=-1;i<=1;i++){
                var p=supplies+new Vector3(i*.453f,-.037f,i==0?-.245f:-.06f);
                var frame=Quaternion.Euler(i*5,24+i*29,i*7);
                var fabric=i==0?rust:linen;
                fabric.Turn(p,frame,(.165f,-.033f),(.222f,.075f),(.24f,.181f),(.177f,.30f),
                    (.055f,.36f),(.061f,.384f),(.113f,.452f),(.059f,.432f),(0,.39f));
                rope.Turn(p,frame,(.065f,.35f),(.078f,.365f),(.073f,.39f),(.06f,.39f));
                var knot=p+frame*new Vector3(0,.37f,-.067f);
                rope.Pole(knot,knot+frame*new Vector3(-.113f,-.085f,-.119f),.018f,.009f);
            }
            BoundRoll(supplies+new Vector3(.064f,.103f,.38f),-9,blue,rope);

            // A low stack of cut wood clear of the central fire ring.
            var pile=hearth+new Vector3(1.48f,0,-.55f);
            shade.Cast(pile,.94f,.64f,.22f,-14);
            for(int i=0;i<5;i++){
                var mid=pile+new Vector3(.031f*i,i<3?.057f:.202f,(i<3?i-1:i-3.5f)*.184f);
                var axis=Quaternion.Euler(0,-9-i*2,0)*Vector3.right;
                var a=mid-axis*(.33f+i*.023f);var b=mid+axis*.374f;
                wood.Pole(a,b,.09f,.094f);
                linen.Pole(a,a-axis*.01f,.077f,.075f);
                linen.Pole(b,b+axis*.01f,.079f,.077f);
            }

            var mat=hearth+new Vector3(1.39f,.008f,1.44f);
            shade.Cast(mat,.88f,.62f,.09f,-18);
            var turn=Quaternion.Euler(0,-18,0);
            Vector3 Cloth(int i,int j)=>mat+turn*new Vector3((i-3)*.14f,
                i==0||i==6||j==0||j==4?-.046f:.01f*Mathf.Sin(i*3+j),(j-2)*.154f);
            for(int i=0;i<6;i++)for(int j=0;j<4;j++){
                var textile=i==0||i==5?linen:rust;
                textile.Face(Cloth(i,j),Cloth(i,j+1),Cloth(i+1,j+1));
                textile.Face(Cloth(i,j),Cloth(i+1,j+1),Cloth(i+1,j));
            }
            for(int s=-1;s<=1;s+=2){
                var bowl=mat+turn*new Vector3(s*.152f,0,s*.052f);
                wood.Turn(bowl,Quaternion.identity,(.05f,-.015f),(.103f,.032f),(.126f,.092f),
                    (.109f,.093f),(.083f,.044f),(0,.022f));
            }
        }

        // The two closed shelters occupy the authored opaque strips. A high
        // tan wedge and a lower blue fly share a cut, but pitch differently.
        private static void PitchCanvas(Vector3 center,int side,ForestBatch poles,ForestBatch canvas,
            ForestBatch trim,ForestBatch rope,ForestBatch shadow)
        {
            float height=side==1?1.84f:1.62f;
            var front=center+Vector3.back*.90f;
            var back=center+Vector3.forward*.89f;
            var peak=front+new Vector3(side==1?.15f:-.37f,height,0);
            var rear=back+new Vector3(.08f*side,height-(side==1?.43f:.06f),0);
            const int panels=8;
            const float step=1f/panels;
            for(int s=-1;s<=1;s+=2){
                Vector3 Point(float width,float depth)
                {
                    float bow=Mathf.Sin(depth*Mathf.PI);
                    var apex=Vector3.Lerp(peak,rear,depth)-Vector3.up*(side==1?.12f:.20f)*bow;
                    float spread=side==1?1.83f-.32f*depth:1.59f+.22f*depth;
                    var foot=Vector3.Lerp(front,back,depth)+new Vector3(s*(spread-.085f*bow),-.04f,0);
                    float fold=.059f*Mathf.Cos(depth*17f+width*2f+s);
                    float slack=Mathf.Sin(width*Mathf.PI)*(.087f+.12f*bow+fold);
                    return Vector3.Lerp(apex,foot,width)-Vector3.up*slack;
                }
                Vector3 Flap(float t)
                {
                    float pull=Mathf.Sin(t*Mathf.PI);
                    return Vector3.Lerp(peak,front+Vector3.right*s*.60f,t)
                        +new Vector3(s*.29f,-.10f,-.083f)*pull;
                }
                for(int j=0;j<panels;j++){
                    float t=j*step,next=t+step;
                    for(int i=0;i<panels;i++){
                        float w=i*step;
                        bool hem=i==7||j==0||(side<0?i==0:j==7);
                        var panel=hem?trim:canvas;
                        panel.Sheet(Point(w,t),Point(w,next),Point(w+step,next),Point(w+step,t));
                    }
                    // These seams trace mesh edges, avoiding loose floating
                    // cords when the cloth curves away from the guy lines.
                    var edge=new Vector3(s,.85f,0)*.009f;
                    rope.Pole(Point(.875f,t)+edge,Point(.875f,next)+edge,.013f,.013f);
                    rope.Pole(Point(t,.125f)+edge,Point(next,.125f)+edge,.016f,.016f);
                    if(s>0)rope.Pole(Point(0,t),Point(0,next),.03f,.03f);
                    canvas.Face(Point(t,1),Point(next,1),back);
                    canvas.Face(Point(next,1),Point(t,1),back);
                    var fold=Flap(t);var end=Flap(next);
                    if(j>0)canvas.Sheet(Point(t,0),Point(next,0),end,fold);
                    else{
                        canvas.Face(peak,Point(next,0),end);
                        canvas.Face(peak,end,Point(next,0));
                    }
                    rope.Pole(fold,end,.022f,.022f);
                    // Close off the recess at a real roof cross-section. A
                    // translated front triangle would poke through the sag.
                    var inset=Vector3.Lerp(front,back,.25f);
                    shadow.Face(Point(t,.25f),Point(next,.25f),inset);
                    shadow.Face(Point(next,.25f),Point(t,.25f),inset);
                }
                // Crossed poles project beyond the crown, bound in pairs.
                foreach(var crown in new[]{peak,rear}){
                    var foot=new Vector3(center.x+s*.76f,0,crown.z);
                    poles.Pole(foot,crown+new Vector3(-s*.12f,.19f,0),.053f,.046f);
                    if(s>0)rope.Pole(crown-Vector3.up*.061f,crown+Vector3.up*.069f,.088f,.093f);
                }
                for(int end=0;end<2;end++){
                    var peg=center+new Vector3(s*1.98f,0,end==0?-.93f:.91f);
                    var top=peg+new Vector3(s*.071f,.32f,0);
                    poles.Pole(peg,top,.063f,.042f);
                    rope.Pole(Vector3.Lerp(peg,top,.69f),Point(.375f,end==0?.125f:.875f),.020f,.020f);
                    rope.Pole(Vector3.Lerp(peg,top,.64f),Vector3.Lerp(peg,top,.78f),.061f,.060f);
                }
            }
            // Packed kit sits within the existing entrance recess.
            BoundRoll(front+new Vector3(side*.09f,.106f,.075f),-6*side,trim,rope);
        }

        private void DressHearth(Vector3 hearth,Material wood,Material iron,ForestShade shade)
        {
            var blacksmith=new ForestBatch(iron);
            var logs=new ForestBatch(wood);
            var coals=new ForestBatch(Material("Glowing coals",new Color(3.8f,.43f,.04f),true));
            // Tilt and sink individual stones within the existing fire ring.
            var stones=new System.Random(7729);
            foreach(Transform piece in environmentRoot){
                if(piece.name!="Fire ring stone")continue;
                var axis=(piece.position-hearth).normalized;
                piece.position+=axis*Range(stones,-.058f,.042f)-Vector3.up*.022f;
                piece.localScale=new Vector3(Range(stones,.32f,.46f),Range(stones,.22f,.36f),Range(stones,.28f,.42f));
                piece.rotation=Quaternion.Euler(Range(stones,-18,18),Range(stones,0,180),Range(stones,-22,22));
            }
            var rng=new System.Random(138008);
            for(int i=0;i<32;i++){
                var at=hearth+Radial(i*2.39f)*Range(rng,.19f,.52f)+Vector3.up*Range(rng,.16f,.23f);
                coals.Pole(at,at+Vector3.up*.042f,.071f,.035f);
            }
            // A low cooking frame beside the hearth, away from cell centres.
            var pot=hearth+new Vector3(-1.12f,0,.86f);
            var apex=pot+Vector3.up*1.07f;
            for(int i=0;i<3;i++){
                var offset=Radial(i*2.0944f+.24f);
                logs.Pole(pot+offset*.43f,apex+Vector3.up*.12f-offset*.06f,.047f,.036f);
            }
            blacksmith.Turn(pot,Quaternion.identity,(0,.064f),(.14f,.072f),(.226f,.147f),
                (.244f,.24f),(.222f,.307f),(.241f,.333f),(.241f,.355f),(.214f,.355f),
                (.201f,.299f),(.224f,.233f),(.202f,.162f),(0,.092f));
            blacksmith.Pole(apex,pot+Vector3.up*.54f,.019f,.019f);
            for(int side=-1;side<=1;side+=2){
                var bend=pot+new Vector3(side*.18f,.472f,0);
                blacksmith.Pole(pot+Vector3.up*.54f,bend,.016f,.016f);
                blacksmith.Pole(bend,pot+new Vector3(side*.224f,.29f,0),.016f,.016f);
            }
            blacksmith.Finish(this,"Blackened kettle, handle and hook",true);
            logs.Finish(this,"Cook pot tripod",true);
            coals.Finish(this,"Campfire coal fragments");
            shade.Cast(pot,.52f,.49f,.37f);
        }
    }
}
#endif
