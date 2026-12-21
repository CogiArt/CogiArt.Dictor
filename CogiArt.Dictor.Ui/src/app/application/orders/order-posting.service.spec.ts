// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ORDER_BROADCAST_CHANNEL } from '../../domain/constants/order-broadcast.constants';
import { DataOrdersService } from '../../infrastructure/api/data-orders.service';
import { OrderPostingService } from './order-posting.service';

const turn = { orderId: 'o7', state: 'Open', round: 1, question: null, draft: null, attachments: [] };

describe('OrderPostingService', () => {
  const api = { createOrder: vi.fn(), revise: vi.fn() };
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

    service.post({ text: 'Offerte', verbatim: false, templateKey: 'letter', files: [] }).subscribe();
    await settle();

    expect(api.createOrder).toHaveBeenCalledWith({ text: 'Offerte', verbatim: false, templateKey: null }, []);
    expect(heard).toEqual([{ type: 'order-created', orderId: 'o7' }]);
  });

  it('tells nobody when the API refuses the order', async () => {
    api.createOrder.mockReturnValue(throwError(() => new Error('refused')));
    const service = TestBed.inject(OrderPostingService);

    service.post({ text: 'x', verbatim: true, templateKey: 'note', files: [] }).subscribe({ error: () => undefined });
    await settle();

    expect(heard).toEqual([]);
  });

  it('sends the next message of an order and then tells the other windows that it changed', async () => {
    api.revise.mockReturnValue(of({ ...turn, round: 2 }));
    const service = TestBed.inject(OrderPostingService);

    service.revise('o7', 'An die Muster AG').subscribe();
    await settle();

    expect(api.revise).toHaveBeenCalledWith('o7', { text: 'An die Muster AG' }, []);
    expect(heard).toEqual([{ type: 'order-changed', orderId: 'o7' }]);
  });

  it('passes the consent for inserted values only when it is given', () => {
    api.revise.mockReturnValue(of({ ...turn, round: 2 }));
    const service = TestBed.inject(OrderPostingService);

    service.revise('o7', 'Kürzer', [], true).subscribe();

    expect(api.revise).toHaveBeenCalledWith('o7', { text: 'Kürzer', confirmInsertedValues: true }, []);
  });

  it('reports orders created or changed in another window and ignores other messages', async () => {
    const service = TestBed.inject(OrderPostingService);
    const touched: string[] = [];
    service.touchedElsewhere.subscribe((orderId) => touched.push(orderId));

    listener.postMessage({ type: 'something-else', orderId: 'o1' });
    listener.postMessage({ type: 'order-created', orderId: 42 });
    listener.postMessage({ type: 'order-created', orderId: 'o9' });
    listener.postMessage({ type: 'order-changed', orderId: 'o3' });
    await settle();

    expect(touched).toEqual(['o9', 'o3']);
  });
});
