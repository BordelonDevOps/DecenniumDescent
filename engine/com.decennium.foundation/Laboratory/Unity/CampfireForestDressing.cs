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
            ForestShade shade, Material cloth, Material rust)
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
            var shadow = new ForestBatch(Material("Inside the canvas",new Color(.056f,.034f,.032f)));
            var thread = new ForestBatch(Material("Twisted guy ropes",new Color(.74f,.60f,.41f)));
            foreach(int x in new[]{6,9}){
                if(!CampfireApproachProfile.Opaque(x,11)||!CampfireApproachProfile.Opaque(x+1,11))continue;
                var center=(Position(x,11)+Position(x+1,11))*.5f;
                PitchCanvas(center,x==6?1:-1,bark,canvas,seam,thread,shadow);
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

        // A freestanding canvas fly, stretched above the solid ledge. The
        // ridge, angled ropes and stakes all fit in the 2 x 1 opaque strip.
        private static void PitchCanvas(Vector3 center,int side,ForestBatch poles,ForestBatch canvas,
            ForestBatch trim,ForestBatch rope,ForestBatch shadow)
        {
            float height=side==1?1.84f:1.62f;
            float ridge=.19f*side;
            var front=center+Vector3.back*.94f;
            var back=center+Vector3.forward*.86f;
            var peak=front+new Vector3(ridge,height,0);
            var rear=back+new Vector3(ridge-.14f*side,height-.17f,0);
            poles.Pole(peak+Vector3.back*.076f,rear+Vector3.forward*.09f,.061f,.048f);
            for(int s=-1;s<=1;s+=2){
                Vector3 Point(float width,float depth)
                {
                    var apex=Vector3.Lerp(peak,rear,depth);
                    var foot=Vector3.Lerp(front,back,depth)+new Vector3(s*(1.77f-.19f*depth),-.034f,0);
                    var slack=Mathf.Sin(width*Mathf.PI)*(.119f+.15f*Mathf.Sin(depth*Mathf.PI))+.047f*Mathf.Cos(depth*17f)*width;
                    return Vector3.Lerp(apex,foot,width)-Vector3.up*slack;
                }
                for(int j=0;j<5;j++){
                    float z=j*.2f;
                    for(int i=0;i<6;i++){
                        float w=i/6f;
                        var panel=i==5||j==0||i==0&&side<0?trim:canvas;
                        panel.Sheet(Point(w,z),Point(w,z+.2f),Point(w+1/6f,z+.2f),Point(w+1/6f,z));
                    }
                    // The mouth is inset behind the turned-back flaps.
                    var near=Point(z,0);var far=Point(z+.2f,0);
                    canvas.Face(Point(z,1),Point(z+.2f,1),back);
                    canvas.Face(Point(z+.2f,1),Point(z,1),back);
                    var reach=front+Vector3.right*s*.65f;
                    var fold=Vector3.Lerp(peak,reach,z);
                    var next=Vector3.Lerp(peak,reach,z+.2f);
                    canvas.Sheet(near,far,next,fold);
                    rope.Pole(fold,next,.024f,.024f);
                    shadow.Face(near+Vector3.forward*.065f,far+Vector3.forward*.065f,front+Vector3.forward*.065f);
                    shadow.Face(far+Vector3.forward*.065f,near+Vector3.forward*.065f,front+Vector3.forward*.065f);
                }
                // Reinforce the ridge with a stitched repair and tie it down
                // using the actual vertices of each sagging canvas panel.
                if(s==side){
                    const float w=1f/6;
                    var lift=Vector3.up*.008f+Vector3.right*s*.008f;
                    var a=Point(2*w,.4f)+lift;var b=Point(2*w,.6f)+lift;
                    var c=Point(3*w,.6f)+lift;var d=Point(3*w,.4f)+lift;
                    trim.Sheet(a,b,c,d);
                    for(int k=0;k<4;k++){
                        float t=.13f+.23f*k;
                        rope.Pole(Vector3.Lerp(a,b,t)-Vector3.right*s*.03f,
                            Vector3.Lerp(a,b,t+.06f)+Vector3.right*s*.03f,.011f,.011f);
                    }
                }
                var peg=front+Vector3.right*s*1.99f;
                poles.Pole(peg,peg+Vector3.up*.33f,.066f,.046f);
                rope.Pole(peg+Vector3.up*.22f,Point(.52f,.14f),.021f,.021f);
                poles.Pole(front+Vector3.right*s*.57f,peak+new Vector3(-s*.06f,.16f,0),.043f,.052f);
                // Rope follows the sag of the sheet along its full length.
                for(int k=0;k<5;k++){
                    var lift=Vector3.up*.009f;
                    rope.Pole(Point(.18f,k*.2f)+lift,Point(.18f,(k+1)*.2f)+lift,.014f,.014f);
                    rope.Pole(Point(.82f,k*.2f)+lift,Point(.82f,(k+1)*.2f)+lift,.013f,.013f);
                }
            }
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
            blacksmith.Pole(apex,pot+Vector3.up*.50f,.019f,.019f);
            for(int side=-1;side<=1;side+=2)
                blacksmith.Pole(pot+Vector3.up*.50f,pot+new Vector3(side*.19f,.30f,0),.016f,.016f);
            blacksmith.Finish(this,"Kettle handle and hook");
            logs.Finish(this,"Cook pot tripod",true);
            coals.Finish(this,"Campfire coal fragments");
            shade.Cast(pot,.52f,.49f,.37f);
        }
    }
}
#endif
