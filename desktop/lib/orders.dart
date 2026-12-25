part of 'main.dart';

class OrdersPage extends StatefulWidget {
  const OrdersPage({
    super.key,
    required this.api,
    required this.name,
    required this.onLogout,
  });
  final SkiHubApi api;
  final String name;
  final VoidCallback? onLogout;
  @override
  State<OrdersPage> createState() => _OrdersPageState();
}

class _OrdersPageState extends State<OrdersPage> {
  List<Map<String, dynamic>> _orders = [];
  int _page = 1, _total = 0;
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    if (!mounted) return;
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final data = await widget.api._request(
        'GET',
        '/api/orders?page=$_page&pageSize=20',
      );
      if (mounted) {
        setState(() {
          _orders = (data['items'] as List).cast<Map<String, dynamic>>();
          _total = data['totalCount'] as int;
        });
      }
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _status(Map<String, dynamic> order, int status) async {
    try {
      await widget.api._request(
        'PUT',
        '/api/orders/${order['id']}/status',
        body: {'status': status},
      );
      await _load();
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
      }
    }
  }

  String _statusName(int value) => switch (value) {
    1 => 'Zaprimljena',
    2 => 'U obradi',
    3 => 'Poslana',
    4 => 'Spremna za preuzimanje',
    5 => 'Završena',
    6 => 'Otkazana',
    _ => 'Nepoznat status',
  };
  String _fulfillmentName(int value) =>
      value == 1 ? 'Dostava' : 'Lično preuzimanje';

  List<int> _nextStatuses(Map<String, dynamic> order) {
    final status = order['status'] as int;
    if (status == 1) return [2, 6];
    if (status == 2) return order['fulfillment'] == 1 ? [3, 6] : [4, 6];
    if (status == 3 || status == 4) return [5];
    return [];
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: const Text('Narudžbe'),
      actions: [
        const ThemeToggleButton(),
        Center(child: Text(widget.name)),
        const SizedBox(width: 16),
        IconButton(
          tooltip: 'Osvježi',
          onPressed: _loading ? null : _load,
          icon: const Icon(Icons.refresh),
        ),
        TextButton.icon(
          onPressed: widget.onLogout,
          icon: const Icon(Icons.logout),
          label: const Text('Odjavi se'),
        ),
        const SizedBox(width: 16),
      ],
    ),
    body: _loading
        ? const Center(child: CircularProgressIndicator())
        : _error != null
        ? Center(child: Text(_error!))
        : Column(
            children: [
              Expanded(
                child: _orders.isEmpty
                    ? const Center(child: Text('Još nema narudžbi.'))
                    : ListView.separated(
                        padding: const EdgeInsets.all(24),
                        itemCount: _orders.length,
                        separatorBuilder: (_, _) => const SizedBox(height: 12),
                        itemBuilder: (context, index) {
                          final order = _orders[index];
                          final items = (order['items'] as List)
                              .cast<Map<String, dynamic>>();
                          final status = order['status'] as int;
                          final next = _nextStatuses(order);
                          return Card(
                            child: ExpansionTile(
                              title: Text(
                                'Narudžba #${order['id']} · ${order['customer']}',
                              ),
                              subtitle: Text(
                                '${_fulfillmentName(order['fulfillment'] as int)} · ${_statusName(status)} · ${(order['total'] as num).toStringAsFixed(2)} EUR',
                              ),
                              children: [
                                Padding(
                                  padding: const EdgeInsets.fromLTRB(
                                    20,
                                    0,
                                    20,
                                    12,
                                  ),
                                  child: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Text(order['address'] as String),
                                      const SizedBox(height: 8),
                                      for (final item in items)
                                        Text(
                                          '${item['product']} · ${item['size']} · SKU ${item['sku']} · ${item['quantity']} × ${(item['unitPrice'] as num).toStringAsFixed(2)} EUR',
                                        ),
                                      if (next.isNotEmpty) ...[
                                        const SizedBox(height: 12),
                                        Wrap(
                                          spacing: 8,
                                          children: [
                                            for (final value in next)
                                              OutlinedButton(
                                                onPressed: () =>
                                                    _status(order, value),
                                                child: Text(
                                                  'Označi: ${_statusName(value)}',
                                                ),
                                              ),
                                          ],
                                        ),
                                      ],
                                    ],
                                  ),
                                ),
                              ],
                            ),
                          );
                        },
                      ),
              ),
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 4, 16, 12),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.end,
                  children: [
                    Text('Ukupno: $_total'),
                    IconButton(
                      tooltip: 'Prethodna stranica',
                      onPressed: _page > 1
                          ? () {
                              setState(() => _page--);
                              _load();
                            }
                          : null,
                      icon: const Icon(Icons.chevron_left),
                    ),
                    Text('$_page'),
                    IconButton(
                      tooltip: 'Sljedeća stranica',
                      onPressed: _page * 20 < _total
                          ? () {
                              setState(() => _page++);
                              _load();
                            }
                          : null,
                      icon: const Icon(Icons.chevron_right),
                    ),
                  ],
                ),
              ),
            ],
          ),
  );
}
