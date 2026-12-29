using DG.Tweening;
using PlushParade.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Tool=PlushParade.Core.Tool;

namespace PlushParade
{
    // Partial file: Button Garland ribbon construction, button styling, and 3D tool activation flourishes.
    public sealed partial class GameBootstrap
    {
        /// <summary>Enamel icon images, procedural button faces, reusable 3D props, and pooled UI burst stars.</summary>
        readonly Image[] icons=new Image[5];
        readonly GarlandButton[] cloth=new GarlandButton[5];
        readonly Transform[] pieces=new Transform[5];
        readonly Text[] stars=new Text[6];

        /// <summary>Pastel button fill and contrasting stitched-rim palettes indexed by Tool enum value.</summary>
        readonly Color32[] pastel={new(143,222,208,255),new(255,214,137,255),new(255,161,190,255),new(165,204,255,255),new(199,172,238,255)};
        readonly Color32[] edges={new(31,115,110,255),new(146,80,34,255),new(161,53,97,255),new(62,87,163,255),new(92,67,141,255)};

        /// <summary>Ribbon backdrop behind the circular tool buttons.</summary>
        RectTransform ribbon;

        /// <summary>Active DOTween sequence animating the flying tool model and glint burst.</summary>
        Sequence flourish;

        /// <summary>True while running a developer test scenario (suppresses campaign win saving).</summary>
        bool testBoard;

        /// <summary>Creates the purple ribbon, five stitched button controls, hidden 3D tool props, and six pooled burst stars.</summary>
        void MakeGarland()
        {
            var band=Chip(toolsRoot,"",0,103,750,78,26);
            ribbon=Face(band);
            Tint(band,new Color32(169,135,202,255));
            var seam=Chip(ribbon,"",0,5,740,60,26,false);
            Tint(seam,new Color32(208,186,234,255));
            for(int i=0;i<5;i++)
            {
                var label=buttons[i]=Chip(toolsRoot,Caption((Tool)i),0,116,206,206,44);
                var face=Face(label);
                face.GetComponent<Image>().enabled=false;
                var circle=Layer(face,"Stitched button");
                cloth[i]=circle.gameObject.AddComponent<GarlandButton>();
                cloth[i].raycastTarget=false;
                var image=Layer(face,"Enamel").gameObject.AddComponent<Image>();
                icons[i]=image;
                image.raycastTarget=false;
                image.preserveAspect=true;
                var definition=Definition((Tool)i);
                image.sprite=definition?definition.icon:null;
                image.enabled=image.sprite;
                label.rectTransform.SetAsLastSibling();
                // Pre-instantiate each tool's 3D prop once so activations avoid runtime GC spikes.
                if (definition && definition.model)
                {
                    var model=Instantiate(definition.model,transform);
                    model.SetActive(false);
                    pieces[i]=model.transform;
                }
            }
            for(int i=0;i<stars.Length;i++)
            {
                stars[i]=Chip(toolsRoot,"+",0,0,62,62,56,false);
                Face(stars[i]).GetComponent<Image>().enabled=false;
                stars[i].color=i%2==0?new Color32(255,234,125,255):Color.white;
                Face(stars[i]).gameObject.SetActive(false);
            }
        }

        /// <summary>Updates one garland button's colors, icon tint, lock/spent state, and charge badge (or fallback caption).</summary>
        void StyleButton(int i,float size,bool enabled,bool chosen,bool locked)
        {
            var text=buttons[i];
            int charges=session.Charges((Tool)i);
            cloth[i].Style(pastel[i],edges[i],enabled,chosen,locked,charges==0);
            var image=icons[i];
            image.color=enabled?Color.white:new Color(.7f,.68f,.75f,.72f);
            image.rectTransform.sizeDelta=Vector2.one*(-size*.255f);
            image.rectTransform.anchoredPosition=new Vector2(-.025f,.052f)*size;
            text.rectTransform.sizeDelta=Vector2.one*size*.36f;
            text.rectTransform.anchoredPosition=new Vector2(.34f,-.309f)*size;
            text.text=charges==0?"0":"1";
            // If no icon sprite is assigned, center the text caption inside the button face instead of a charge count.
            if(!image.enabled)
            {
                text.text=Caption((Tool)i);
                text.rectTransform.anchoredPosition=Vector2.zero;
                text.rectTransform.sizeDelta=new Vector2(size-14,78);
            }
        }

        /// <summary>Kills any active tool flourish animation and hides all 3D tool models and star sprites.</summary>
        void EndFlourish()
        {
            flourish?.Kill();
            flourish=null;
            foreach(var model in pieces) if(model) model.gameObject.SetActive(false);
            foreach(var star in stars) if(star) Face(star).gameObject.SetActive(false);
        }

        /// <summary>
        /// Plays the tool audio cue, punches its button icon, flies the 3D prop to the target box
        /// (including scissors snip halves), and bursts six UI stars on impact.
        /// </summary>
        void PlayTool(Tool t,string box,float duration)
        {
            EndFlourish();
            int i=(int)t;
            feedback.ToolCue(Definition(t)?.sound);
            feedback.StopShake();
            var icon=icons[i].rectTransform;
            icon.DOKill(true);
            icon.DOPunchScale(Vector3.one*.17f,.34f,2).SetId(this);
            if(string.IsNullOrEmpty(box)) return;

            var target=presentation.GuideTarget(box,t==Tool.Hint?Mathf.Max(1,adviceCount):1);
            Vector3 screen=view.WorldToScreenPoint(target);
            screen.z=8;
            Vector3 point=view.ScreenToWorldPoint(screen);
            Vector3 start=icon.position;
            start.z=8;
            var model=pieces[i];
            flourish=DOTween.Sequence().SetId(this);

            // Animate the 3D tool prop flying from the button to the target box.
            if(model)
            {
                model.gameObject.SetActive(true);
                model.position=view.ScreenToWorldPoint(start);
                model.rotation=view.transform.rotation*Quaternion.Euler(0,180,t==Tool.Scissors?-42:18);
                model.localScale=Vector3.one*.04f;
                // Scissors animate their left and right blade halves apart and back together in a snip.
                if(t==Tool.Scissors)
                {
                    foreach(Transform half in model)
                    {
                        if(half.name=="Pivot") continue;
                        float sign=half.name=="East"?1:-1;
                        half.localRotation=Quaternion.Euler(0,0,-7*sign);
                        flourish.Insert(duration*.34f,half.DOLocalRotate(Vector3.forward*(17*sign),duration*.15f).SetEase(Ease.InQuad));
                        flourish.Insert(duration*.56f,half.DOLocalRotate(Vector3.zero,duration*.21f));
                    }
                }
                float reach=t==Tool.Thimble?1.05f:1.28f;
                flourish.Insert(0,model.DOMove(point,duration*.43f).SetEase(Ease.OutCubic));
                flourish.Insert(0,model.DOScale(reach,duration*.45f).SetEase(Ease.OutBack));
                flourish.Insert(0,model.DORotateQuaternion(view.transform.rotation*Quaternion.Euler(0,180,t==Tool.Scissors?9:-8),duration*.54f));
                flourish.Insert(duration*.46f,model.DOPunchPosition(view.transform.up*(t==Tool.Thimble?.48f:.18f),duration*.27f,2));
                flourish.Insert(duration*.72f,model.DOScale(.01f,duration*.28f).SetEase(Ease.InBack));
            }

            // Radiate six rotating UI star sparkles outward at the moment the tool hits.
            for(int j=0;j<stars.Length;j++)
            {
                var star=Face(stars[j]);
                star.gameObject.SetActive(true);
                star.localScale=Vector3.zero;
                star.position=new Vector3(screen.x,screen.y,0);
                float angle=j*60+15;
                star.localRotation=Quaternion.Euler(0,0,angle);
                var dir=Quaternion.Euler(0,0,angle)*Vector3.right;
                flourish.Insert(duration*.39f,star.DOScale(j%2==0?1:.75f,duration*.22f));
                flourish.Insert(duration*.39f,star.DOMove(star.position+dir*151*hud.GetComponent<Canvas>().scaleFactor,duration*.59f).SetEase(Ease.OutQuad));
                flourish.Insert(duration*.72f,star.DOScale(0,duration*.27f));
            }
            flourish.OnComplete(()=>{if(model)model.gameObject.SetActive(false);foreach(var star in stars) Face(star).gameObject.SetActive(false);});
        }
    }
}
