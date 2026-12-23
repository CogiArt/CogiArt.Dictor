// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { TestBed } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';
import { FilingsService } from '../filings/filings.service';
import { OrderOverviewStore } from './order-overview.store';
import { OrderPostingService } from './order-posting.service';
import { OrdersService } from './orders.service';

describe('OrderOverviewStore', () => {
  const orders = { list: vi.fn() };
  const filings = { list: vi.fn() };
  let elsewhere: Subject<string>;

  const create = (): OrderOverviewStore => {
    elsewhere = new Subject<string>();
    TestBed.configureTestingModule({
      providers: [
        { provide: OrdersService, useValue: orders },
        { provide: FilingsService, useValue: filings },
        { provide: OrderPostingService, useValue: { touchedElsewhere: elsewhere } },
      ],
    });
    return TestBed.inject(OrderOverviewStore);
  };

  beforeEach(() => {
    vi.clearAllMocks();
    orders.list.mockReturnValue(of([{ id: 'o1' }]));
    filings.list.mockReturnValue(of([{ id: 'f1' }]));
  });

  it('knows nothing until it is refreshed', () => {
    const store = create();

    expect(store.orders()).toBeNull();
    store.refresh();
    expect(store.orders()).toEqual([{ id: 'o1' }]);
    expect(store.filings()).toEqual([{ id: 'f1' }]);
  });

  it('loads again when another window created or continued an order', () => {
    const store = create();
    store.refresh();
    orders.list.mockReturnValue(of([{ id: 'o2' }, { id: 'o1' }]));

    elsewhere.next('o2');

    expect(store.orders()).toHaveLength(2);
  });

  it('keeps what it has and names the problem when a later load fails, and forgets the problem after the next one', () => {
    const store = create();
    store.refresh();
    orders.list.mockReturnValueOnce(throwError(() => new Error('offline')));

    store.refresh();
    expect(store.orders()).toEqual([{ id: 'o1' }]);
    expect(store.ordersErrorKey()).not.toBeNull();

    store.refresh();
    expect(store.ordersErrorKey()).toBeNull();
  });
});
