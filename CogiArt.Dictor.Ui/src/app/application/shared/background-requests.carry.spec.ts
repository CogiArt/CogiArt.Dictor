// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { Observable } from 'rxjs';
import { BackgroundRequestsService } from './background-requests.service';

describe('a request subscribed later', () => {
  const service = new BackgroundRequestsService();
  const seen: boolean[] = [];
  const request = new Observable<void>((subscriber) => {
    seen.push(service.active);
    subscriber.complete();
  });

  it('keeps the mark of the moment it was prepared in', () => {
    const marked = service.run(() => service.carry());
    const unmarked = service.carry();

    marked(request).subscribe();
    unmarked(request).subscribe();

    expect(seen).toEqual([true, false]);
  });
});
