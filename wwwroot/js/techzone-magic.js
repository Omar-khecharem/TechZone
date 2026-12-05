(() => {
    "use strict";

    const magicForm = document.querySelector("[data-magic-form]");
    const loading = document.querySelector("[data-magic-loading]");
    const adjustForms = Array.from(document.querySelectorAll("[data-magic-adjust-form]"));
    const lockedButtons = new WeakSet(
        adjustForms.flatMap((form) => Array.from(form.querySelectorAll("button[type='submit']:disabled")))
    );
    let isSubmitting = false;

    const resetSubmitState = () => {
        isSubmitting = false;

        if (magicForm) {
            magicForm.removeAttribute("aria-busy");
            const button = magicForm.querySelector("[data-magic-submit]");

            if (button) {
                button.disabled = false;
                button.classList.remove("is-loading");
            }
        }

        adjustForms.forEach((form) => {
            form.removeAttribute("aria-busy");

            form.querySelectorAll("button[type='submit']").forEach((button) => {
                button.classList.remove("is-loading");

                if (!lockedButtons.has(button)) {
                    button.disabled = false;
                }
            });
        });

        if (loading) {
            loading.hidden = true;
        }
    };

    const beginSubmit = (form) => {
        if (isSubmitting) {
            return false;
        }

        isSubmitting = true;
        form.setAttribute("aria-busy", "true");

        form.querySelectorAll("button[type='submit']").forEach((button) => {
            button.disabled = true;
            button.classList.add("is-loading");
        });

        if (loading) {
            loading.hidden = false;
        }

        return true;
    };

    if (magicForm) {
        magicForm.addEventListener("submit", (event) => {
            if (isSubmitting) {
                event.preventDefault();
                return;
            }

            beginSubmit(magicForm);
        });
    }

    adjustForms.forEach((form) => {
        form.addEventListener("submit", (event) => {
            if (isSubmitting) {
                event.preventDefault();
                return;
            }

            beginSubmit(form);
        });
    });

    const selectionForm = document.querySelector("[data-magic-selection-form]");
    const selectionCheckboxes = Array.from(document.querySelectorAll("[data-magic-product-select]"));
    const selectionCount = document.querySelector("[data-magic-selection-count]");
    const selectionNoun = document.querySelector("[data-magic-selection-noun]");
    const selectionSubmit = document.querySelector("[data-magic-selection-submit]");
    const selectionSubmitLabel = document.querySelector("[data-magic-selection-submit-label]");
    const selectionFeedback = document.querySelector("[data-magic-selection-feedback]");
    const selectAllButton = document.querySelector("[data-magic-select-all]");
    const selectNoneButton = document.querySelector("[data-magic-select-none]");
    let selectionBusy = false;

    const formatPrice = (value) => {
        const amount = Number(value);

        return Number.isFinite(amount)
            ? amount.toLocaleString("fr-FR", {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            })
            : "";
    };

    const updateSelectionState = () => {
        const selectable = selectionCheckboxes.filter((checkbox) => !checkbox.disabled);
        const checkedCount = selectable.filter((checkbox) => checkbox.checked).length;

        if (selectionCount) {
            selectionCount.textContent = String(checkedCount);
        }

        if (selectionNoun) {
            selectionNoun.textContent = checkedCount > 1
                ? "produits sélectionnés"
                : "produit sélectionné";
        }

        if (selectionSubmitLabel) {
            selectionSubmitLabel.textContent = checkedCount > 1
                ? `Ajouter ${checkedCount} produits`
                : "Ajouter le produit";
        }

        selectionCheckboxes.forEach((checkbox) => {
            const card = checkbox.closest(".tm-card");
            const label = checkbox
                .closest(".tm-card-select")
                ?.querySelector("[data-magic-select-label]");

            card?.classList.toggle("is-selected", checkbox.checked && !checkbox.disabled);

            if (!label) {
                return;
            }

            label.textContent = checkbox.disabled
                ? "Indisponible"
                : checkbox.checked
                    ? "Inclus dans l’ajout groupé"
                    : "Ajouter à l’ajout groupé";
        });

        if (selectAllButton) {
            selectAllButton.disabled = checkedCount === selectable.length;
        }

        if (selectNoneButton) {
            selectNoneButton.disabled = checkedCount === 0;
        }

        if (selectionSubmit) {
            selectionSubmit.disabled = checkedCount === 0 || selectionBusy;
            selectionSubmit.classList.toggle("is-loading", selectionBusy);
        }
    };

    const updateCartBadge = (quantity) => {
        const icon = document.querySelector(".tz-action-cart .tz-action-icon");

        if (!icon) {
            return;
        }

        const badge = icon.querySelector(".tz-cart-count");
        const count = Number(quantity);

        if (!Number.isFinite(count) || count <= 0) {
            badge?.remove();
            return;
        }

        const target = badge ?? document.createElement("span");
        target.className = "tz-cart-count";
        target.textContent = count > 99 ? "99+" : String(count);
        target.setAttribute("aria-label", `${count} article(s) dans le panier`);

        if (!badge) {
            icon.appendChild(target);
        }
    };

    const createFeedbackItem = (item) => {
        const entry = document.createElement("li");
        entry.className = `tm-feedback-item ${item.added ? "is-success" : "is-error"}`;

        const marker = document.createElement("span");
        marker.setAttribute("aria-hidden", "true");
        marker.textContent = item.added ? "✓" : "!";

        const text = document.createElement("span");
        const price = item.added && item.currentPrice != null
            ? ` — ${formatPrice(item.currentPrice)} DT`
            : "";
        text.textContent = `${item.productName}${price} : ${item.message}`;

        entry.append(marker, text);
        return entry;
    };

    const renderSelectionFeedback = (result) => {
        if (!selectionFeedback) {
            return;
        }

        selectionFeedback.replaceChildren();

        const head = document.createElement("div");
        head.className = "tm-feedback-head";

        const title = document.createElement("strong");
        title.textContent = result.addedCount > 1
            ? `${result.addedCount} produits ajoutés`
            : result.addedCount === 1
                ? "1 produit ajouté"
                : "Aucun produit ajouté";

        const detail = document.createElement("span");
        detail.textContent = result.hasFailures
            ? result.failedCount > 1
                ? `${result.failedCount} produits non ajoutés`
                : "1 produit non ajouté"
            : "Votre panier est à jour.";

        head.append(title, detail);
        selectionFeedback.append(head);

        if (Array.isArray(result.items) && result.items.length > 0) {
            const list = document.createElement("ul");
            list.className = "tm-feedback-list";

            result.items.forEach((item) => list.append(createFeedbackItem(item)));
            selectionFeedback.append(list);
        }

        if (result.cartUrl) {
            const link = document.createElement("a");
            link.className = "tm-feedback-cart";
            link.href = result.cartUrl;
            const cartQuantity = Number(result.cartQuantity ?? 0);
            link.textContent = cartQuantity > 1
                ? `Voir mon panier (${cartQuantity} articles)`
                : `Voir mon panier (${cartQuantity} article)`;
            selectionFeedback.append(link);
        }

        selectionFeedback.hidden = false;
    };

    const showSelectionError = (message) => {
        if (!selectionFeedback) {
            return;
        }

        selectionFeedback.replaceChildren();

        const head = document.createElement("div");
        head.className = "tm-feedback-head";

        const title = document.createElement("strong");
        title.textContent = "Ajout impossible";

        const detail = document.createElement("span");
        detail.textContent = message;

        head.append(title, detail);
        selectionFeedback.append(head);
        selectionFeedback.hidden = false;
    };

    selectionCheckboxes.forEach((checkbox) => {
        checkbox.addEventListener("change", updateSelectionState);
    });

    selectAllButton?.addEventListener("click", () => {
        selectionCheckboxes.forEach((checkbox) => {
            if (!checkbox.disabled) {
                checkbox.checked = true;
            }
        });

        updateSelectionState();
    });

    selectNoneButton?.addEventListener("click", () => {
        selectionCheckboxes.forEach((checkbox) => {
            checkbox.checked = false;
        });

        updateSelectionState();
    });

    updateSelectionState();

    window.addEventListener("pageshow", () => {
        resetSubmitState();
        selectionBusy = false;
        updateSelectionState();

        document.querySelectorAll("[data-magic-add-form]").forEach((form) => {
            form.dataset.busy = "false";
            const button = form.querySelector("button[type='submit']");

            if (button) {
                button.disabled = false;
            }
        });
    });

    if (!window.fetch || !window.FormData || !window.URL) {
        return;
    }

    if (selectionForm) {
        selectionForm.addEventListener("submit", async (event) => {
            event.preventDefault();

            if (selectionBusy) {
                return;
            }

            const selected = selectionCheckboxes.filter(
                (checkbox) => checkbox.checked && !checkbox.disabled);

            if (selected.length === 0) {
                showSelectionError("Sélectionnez au moins un produit à ajouter au panier.");
                return;
            }

            selectionBusy = true;
            updateSelectionState();

            try {
                const response = await fetch(selectionForm.action, {
                    method: "POST",
                    body: new FormData(selectionForm),
                    credentials: "same-origin",
                    headers: {
                        "X-Requested-With": "XMLHttpRequest"
                    }
                });

                const finalUrl = new URL(response.url, window.location.href);
                const redirectedToLogin = /\/Account\/(Login|AccessDenied)$/i.test(finalUrl.pathname);

                if (redirectedToLogin) {
                    window.location.assign(finalUrl.href);
                    return;
                }

                if (!response.ok) {
                    let message = "L'ajout au panier n'a pas pu être effectué.";

                    try {
                        const error = await response.json();

                        if (error?.message) {
                            message = error.message;
                        }
                    } catch {
                    }

                    showSelectionError(message);
                    return;
                }

                const result = await response.json();

                if (!result || !Array.isArray(result.items)) {
                    showSelectionError("La réponse du panier est invalide. Consultez votre panier.");
                    return;
                }

                const addedIds = new Set(
                    result.items
                        .filter((item) => item.added)
                        .map((item) => Number(item.productId)));

                selectionCheckboxes.forEach((checkbox) => {
                    if (addedIds.has(Number(checkbox.value))) {
                        checkbox.checked = false;
                    }
                });

                renderSelectionFeedback(result);
                updateCartBadge(result.cartQuantity);
            } catch {
                showSelectionError(
                    "Connexion interrompue. Vérifiez votre panier avant de réessayer.");
            } finally {
                selectionBusy = false;
                updateSelectionState();
            }
        });
    }

    document.querySelectorAll("[data-magic-add-form]").forEach((form) => {
        form.addEventListener("submit", async (event) => {
            event.preventDefault();

            if (form.dataset.busy === "true") {
                return;
            }

            form.dataset.busy = "true";

            const button = form.querySelector("button[type='submit']");
            const label = form.querySelector("[data-magic-add-label]");
            const note = form.querySelector("[data-magic-add-note]");
            const originalLabel = label ? label.textContent : "Ajouter au panier";

            if (button) {
                button.disabled = true;
            }

            if (label) {
                label.textContent = "Ajout…";
            }

            if (note) {
                note.textContent = "";
            }

            try {
                const response = await fetch(form.action, {
                    method: "POST",
                    body: new FormData(form),
                    credentials: "same-origin",
                    headers: {
                        "X-Requested-With": "XMLHttpRequest"
                    }
                });

                const finalUrl = new URL(response.url, window.location.href);
                const redirectedToLogin = /\/Account\/(Login|AccessDenied)$/i.test(finalUrl.pathname);

                if (!response.ok || !response.redirected || redirectedToLogin) {
                    throw new Error("Ajout au panier impossible.");
                }

                if (note) {
                    note.textContent = "Ajouté au panier.";
                }

                if (label) {
                    label.textContent = "Ajouté";
                }

                window.setTimeout(() => {
                    if (label) {
                        label.textContent = originalLabel;
                    }

                    if (button) {
                        button.disabled = false;
                    }

                    form.dataset.busy = "false";
                }, 1800);
            } catch {
                if (label) {
                    label.textContent = originalLabel;
                }

                if (note) {
                    note.textContent = "";
                }

                if (button) {
                    button.disabled = false;
                }

                form.dataset.busy = "false";
                form.submit();
            }
        });
    });

    const prefersReducedMotion = window.matchMedia
        && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const magicResults = document.querySelector("[data-magic-results]");

    if (magicResults && window.location.hash === "#resultats") {
        magicResults.classList.add("is-arriving");

        if (!prefersReducedMotion) {
            window.setTimeout(() => {
                magicResults.scrollIntoView({ behavior: "smooth", block: "start" });
            }, 120);
        }

        window.setTimeout(() => {
            magicResults.classList.remove("is-arriving");
        }, 1900);
    }
})();
