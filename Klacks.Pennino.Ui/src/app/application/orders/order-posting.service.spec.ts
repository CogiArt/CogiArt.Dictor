// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ORDER_BROADCAST_CHANNEL } from '../../domain/constants/order-broadcast.constants';
import { DataOrdersService } from '../../infrastructure/api/data-orders.service';
import { OrderPostingService } from './order-posting.service';

const turn = { orderId: 'o7', state: 'Open', round: 1, question: null, draft: null };

describe('OrderPostingService', () => {
  const api = { createOrder: vi.fn() };
  let listener: BroadcastChannel;
  let heard: unknown[];

  beforeEach(() => {
    vi.clearAllMocks();
    heard = [];
    listener = new BroadcastChannel(ORDER_BROADCAST_CHANNEL);
    listener.onmessage = (event: MessageEvent<unknown>) => heard.push(event.data);
    TestBed.configureTestingModule({ providers: [{ provide: DataOrdersService, useValue: api }] });
  });

  afterEach(() => {
    listener.close();
    TestBed.resetTestingModule();
  });

  const settle = (): Promise<void> => new Promise((resolve) => setTimeout(resolve, 20));

  it('posts the order (template only when verbatim) and then tells the other windows', async () => {
    api.createOrder.mockReturnValue(of(turn));
    const service = TestBed.inject(OrderPostingService);

    service.post({ text: 'Offerte', verbatim: false, templateKey: 'letter' }).subscribe();
    await settle();

    expect(api.createOrder).toHaveBeenCalledWith({ text: 'Offerte', verbatim: false, templateKey: null });
    expect(heard).toEqual([{ type: 'order-created', orderId: 'o7' }]);
  });

  it('tells nobody when the API refuses the order', async () => {
    api.createOrder.mockReturnValue(throwError(() => new Error('refused')));
    const service = TestBed.inject(OrderPostingService);

    service.post({ text: 'x', verbatim: true, templateKey: 'note' }).subscribe({ error: () => undefined });
    await settle();

    expect(heard).toEqual([]);
  });

  it('reports orders created in another window and ignores other messages', async () => {
    const service = TestBed.inject(OrderPostingService);
    const created: string[] = [];
    service.createdElsewhere.subscribe((orderId) => created.push(orderId));

    listener.postMessage({ type: 'something-else', orderId: 'o1' });
    listener.postMessage({ type: 'order-created', orderId: 42 });
    listener.postMessage({ type: 'order-created', orderId: 'o9' });
    await settle();

    expect(created).toEqual(['o9']);
  });
});
