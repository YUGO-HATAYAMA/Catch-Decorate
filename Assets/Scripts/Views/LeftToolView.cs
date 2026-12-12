using CatchAndDecorate.Models;
using UnityEngine;

namespace CatchAndDecorate.Views
{
    public sealed class LeftToolView
    {
        private readonly GameObject tongs;
        private readonly GameObject pipingBag;

        public LeftToolView(GameObject tongs, GameObject pipingBag)
        {
            this.tongs = tongs;
            this.pipingBag = pipingBag;
        }

        public void Show(LeftTool tool)
        {
            tongs.SetActive(tool == LeftTool.Tongs);
            pipingBag.SetActive(tool == LeftTool.PipingBag);
        }
    }
}
