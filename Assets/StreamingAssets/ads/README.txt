Ad images for the boards in the arena
=====================================

The game draws its own ads for made-up brands. To show real sponsor ads instead,
put image files in this folder and list them in booth.json (one folder up):

  "adImages":     ["ads/wide1.png", "ads/wide2.png"],
  "bannerImages": ["ads/tall1.png"]

adImages      Boards on the wall around the floor (8 of them).
              8:1, for example 1024 x 128 pixels.
bannerImages  The two big boards beside the screen.
              14:15, for example 560 x 600 pixels.

PNG or JPG. File names may use letters, digits, "_", "-" and "." only.
Up to 12 images in each list. The boards cycle through them every few seconds.
If only one list is given, the other keeps the built-in ads.
Restart the game (or reload the page) after changing booth.json.
