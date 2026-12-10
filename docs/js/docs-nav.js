(function () {
  const sidebar = document.querySelector(".sidebar");
  if (!sidebar) return;

  const nav = sidebar.querySelector("nav");
  if (!nav) return;

  nav.querySelectorAll(".nav-section").forEach((section) => {
    const title = section.querySelector(".nav-title");
    const links = Array.from(section.querySelectorAll(":scope > a"));
    if (!title || links.length === 0) return;

    const details = document.createElement("details");
    details.className = "nav-menu";
    if (section.querySelector("a.active")) details.open = true;

    const summary = document.createElement("summary");
    summary.className = "nav-title";
    summary.textContent = title.textContent;
    details.appendChild(summary);

    links.forEach((link) => details.appendChild(link));
    section.replaceWith(details);
  });

  const activeLink = nav.querySelector("a.active");
  if (!activeLink) return;

  const headings = Array.from(document.querySelectorAll(".content section h2"));
  if (headings.length === 0) return;

  const subsectionMenu = document.createElement("div");
  subsectionMenu.className = "nav-subsections";

  headings.forEach((heading, index) => {
    if (!heading.id) {
      heading.id = "section-" + (index + 1);
    }
    const link = document.createElement("a");
    link.href = "#" + heading.id;
    link.textContent = heading.textContent;
    subsectionMenu.appendChild(link);
  });

  activeLink.insertAdjacentElement("afterend", subsectionMenu);
})();
