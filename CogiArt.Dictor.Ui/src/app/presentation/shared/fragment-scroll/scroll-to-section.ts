// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * Scrolls a page to the section named in the address, once it is rendered; the router's anchor scrolling only moves the window,
 * while these pages scroll inside the frame. Call it in an injection context of the page.
 * @param sections - Ids of the elements of this page that can be named
 * @param open - Opens what a named section lies in, before it is scrolled to
 * @returns again - Scrolls once more, after content above the section has arrived
 */
import { afterNextRender, DOCUMENT, inject, Injector } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';

export function scrollToSection(sections: readonly string[], open?: (section: string) => void): () => void {
  const document = inject(DOCUMENT);
  const injector = inject(Injector);
  let wanted: string | null = null;
  const again = (): void => {
    const section = wanted;
    if (section === null) return;
    open?.(section);
    afterNextRender(() => document.getElementById(section)?.scrollIntoView({ block: 'start' }), { injector });
  };
  inject(ActivatedRoute)
    .fragment.pipe(takeUntilDestroyed())
    .subscribe((fragment) => {
      wanted = fragment !== null && sections.includes(fragment) ? fragment : null;
      again();
    });
  return again;
}
