(() => {
  const trigger = document.querySelector("#show-search");
  const dialog = document.querySelector("#wiki-search-dialog");
  const input = document.querySelector("#wiki-search");
  const results = document.querySelector("#search-results");
  const empty = document.querySelector("#search-empty");

  if (!trigger || !dialog || !input || !results || !empty || typeof dialog.showModal !== "function") {
    return;
  }

  const articles = Array.from(document.querySelectorAll("#wiki-index a[data-search]"), (link) => {
    const title = link.textContent.trim();
    return {
      href: link.getAttribute("href"),
      title,
      searchText: (title + " " + link.dataset.search).toLowerCase(),
    };
  });

  function showResults() {
    const terms = input.value.toLowerCase().trim().split(/\s+/).filter(Boolean);
    const matches = articles.filter((article) => terms.every((term) => article.searchText.includes(term)));

    results.replaceChildren();
    for (const article of matches) {
      const item = document.createElement("li");
      const link = document.createElement("a");
      link.href = article.href;
      link.textContent = article.title;
      item.append(link);
      results.append(item);
    }

    empty.hidden = matches.length > 0;
  }

  function openSearch() {
    if (!dialog.open) {
      input.value = "";
      showResults();
      dialog.showModal();
    }
    input.focus();
  }

  trigger.hidden = false;
  trigger.addEventListener("click", openSearch);
  input.addEventListener("input", showResults);
  input.addEventListener("keydown", (event) => {
    if (event.key === "ArrowDown" && results.firstElementChild) {
      event.preventDefault();
      results.firstElementChild.firstElementChild.focus();
    }
  });
  document.addEventListener("keydown", (event) => {
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
      event.preventDefault();
      openSearch();
    }
  });
})();
