using UnityEngine;

namespace Codebreaker.Editor
{
    public static partial class CodebreakerModeling
    {
        private static void BuildAnalystBook(Transform parent,ModeledOffice office)
        {
            var card=Mat("Manila case folder",new Color(.66f,.50f,.28f),0,.08f);
            var label=Mat("Case file label",new Color(.83f,.80f,.68f),0,.08f);
            var ink=new Color(.16f,.16f,.13f);var redInk=new Color(.43f,.065f,.035f);
            var book=Group(parent,"Codebreaker confidential case file",new Vector3(-2.18f,1.045f,-.025f));
            book.localRotation=Quaternion.Euler(0,-8,0);
            Box(book,"Manila back panel",Vector3.zero,new Vector3(.61f,.007f,.45f),card,.003f);
            for(int i=0;i<6;i++)
                Box(book,"Loose case sheets",new Vector3(.002f*(i%3),.007f+i*.0028f,0),new Vector3(.56f,.0018f,.402f),paper,.0005f);
            for(int i=0;i<CipherHandbook.Methods.Length;i++)
            {
                var tab=Box(book,"Cipher file divider "+(i+1),new Vector3(.297f,.008f+i*.0028f,-.16f+i*.06f),new Vector3(.06f,.003f,.047f),card,.002f);
                Text(tab.transform,(i+1).ToString("00"),new Vector3(0,.002f,0),.018f,ink).transform.localRotation=Quaternion.Euler(90,0,0);
            }
            office.analystBookCover=Group(book,"Scored folder cover",new Vector3(-.298f,.027f,0));
            var cover=office.analystBookCover;
            Box(cover,"Flexible front panel",new Vector3(.298f,0,0),new Vector3(.61f,.006f,.45f),card,.003f);
            Box(cover,"Index shoulder",new Vector3(.115f,0,.239f),new Vector3(.21f,.006f,.052f),card,.004f);
            Text(cover,"NJ / 004",new Vector3(.115f,.004f,.24f),.022f,ink).transform.localRotation=Quaternion.Euler(90,0,0);
            Box(cover,"Typed case label",new Vector3(.305f,.004f,.055f),new Vector3(.43f,.001f,.19f),label,.0005f);
            Text(cover,"CODEBREAKER / 004\nCOUNTERINTELLIGENCE\n\nCIPHER ANALYSIS",new Vector3(.305f,.006f,.06f),.030f,ink).transform.localRotation=Quaternion.Euler(90,0,0);
            var stamp=Text(cover,"CONFIDENTIAL",new Vector3(.32f,.005f,-.12f),.040f,redInk);
            stamp.transform.localRotation=Quaternion.Euler(90,0,-8);
            foreach(float x in new[]{.055f,.073f})
                Box(cover,"Steel paperclip side",new Vector3(x,.007f,.16f),new Vector3(.0025f,.003f,.10f),steel,.001f);
            Box(cover,"Steel paperclip bend",new Vector3(.064f,.007f,.211f),new Vector3(.020f,.003f,.003f),steel,.001f);
            Hit(book.gameObject,OfficeAction.Analysis,0,"CONFIDENTIAL CASE FILE / COMPARE CIPHERS",new Vector3(.68f,.12f,.52f),new Vector3(0,.035f,0));
        }
    }
}
