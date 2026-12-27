const legacy = { "#game": "#game", "#screenshots": "#screenshots" };
if (location.pathname === "/" && legacy[location.hash])
  location.replace("/games/ember-keep" + location.hash);
const boop = document.querySelector("#boop");
let count = 0;
boop?.addEventListener("click", () => {
  boop.querySelector("span").textContent = [
    "Squeak!",
    "One more duck?",
    "Aaaachoo!",
  ][count++ % 3];
  if (!matchMedia("(prefers-reduced-motion: reduce)").matches)
    boop
      .querySelector(".character")
      .animate(
        [
          { scale: "1" },
          { scale: "1.14 .86", rotate: "-7deg" },
          { scale: ".95 1.15", translate: "0 -11%" },
          { scale: "1" },
        ],
        420,
      );
});
